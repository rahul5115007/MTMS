
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using MTMS.Application.Interfaces;
using MTMS.Application.Models.Email;
using MTMS.Infrastructure.Configuration;
using MTMS.Infrastructure.Data;
using MTMS.Infrastructure.Identity;

namespace MTMS.Infrastructure.Services;

public class EmailOtpService : IEmailOtpService
{
    private readonly MTMSDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IEmailService _emailService;
    private readonly EmailOtpSettings _settings;
    private readonly byte[] _hashingKey;

    public EmailOtpService(
        MTMSDbContext context,
        UserManager<ApplicationUser> userManager,
        IEmailService emailService,
        IOptions<EmailOtpSettings> options)
    {
        _context = context;
        _userManager = userManager;
        _emailService = emailService;
        _settings = options.Value;

        if (_settings.Length != 6 ||
            _settings.ExpiryMinutes <= 0 ||
            _settings.MaxAttempts <= 0 ||
            _settings.ResendCooldownSeconds <= 0)
        {
            throw new InvalidOperationException(
                "Email OTP settings are invalid.");
        }

        if (string.IsNullOrWhiteSpace(_settings.HashingKey))
        {
            throw new InvalidOperationException(
                "Email OTP hashing key is not configured.");
        }

        try
        {
            _hashingKey = Convert.FromBase64String(
                _settings.HashingKey);
        }
        catch (FormatException)
        {
            throw new InvalidOperationException(
                "Email OTP hashing key must be valid Base64.");
        }

        if (_hashingKey.Length < 32)
        {
            throw new InvalidOperationException(
                "Email OTP hashing key must contain at least 32 bytes.");
        }
    }

    public async Task<bool> RequestOtpAsync(
        string email,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(email))
            return false;

        var user = await _userManager.FindByEmailAsync(
            email.Trim());

        if (user == null ||
            !user.IsActive ||
            !user.EmailConfirmed ||
            string.IsNullOrWhiteSpace(user.Email))
        {
            return false;
        }

        var now = DateTime.UtcNow;

        var otp = RandomNumberGenerator.GetInt32(0, 1_000_000)
            .ToString("D6");

        var otpHash = HashOtp(otp);

        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.Serializable,
                cancellationToken);

        var existingOtps = await _context.EmailOtps
            .Where(x => x.UserId == user.Id)
            .OrderByDescending(x => x.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        var latestOtp = existingOtps.FirstOrDefault();

        if (latestOtp != null &&
            now < latestOtp.CreatedAtUtc.AddSeconds(
                _settings.ResendCooldownSeconds))
        {
            await transaction.RollbackAsync(cancellationToken);
            return false;
        }

        foreach (var previousOtp in existingOtps)
        {
            if (previousOtp.UsedAtUtc == null &&
                previousOtp.RevokedAtUtc == null)
            {
                previousOtp.RevokedAtUtc = now;
            }
        }

        var emailOtp = new EmailOtp
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            OtpHash = otpHash,
            CreatedAtUtc = now,
            ExpiresAtUtc = now.AddMinutes(
                _settings.ExpiryMinutes),
            FailedAttempts = 0,
            MaxAttempts = _settings.MaxAttempts
        };

        _context.EmailOtps.Add(emailOtp);

        await _context.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        var message = new EmailMessage
        {
            To = user.Email,
            Subject = "Your MTMS login verification code",
            HtmlBody = $"""
                <h2>MTMS Email Verification</h2>
                <p>Hello {System.Net.WebUtility.HtmlEncode(user.FullName)},</p>
                <p>Your login verification code is:</p>
                <h1 style="letter-spacing: 5px;">{otp}</h1>
                <p>This code expires in {_settings.ExpiryMinutes} minutes.</p>
                <p>You can use this code only once.</p>
                <p>If you did not request this code, please ignore this email.</p>
                """
        };

        await _emailService.SendEmailAsync(
            message,
            cancellationToken);

        return true;
    }

    public async Task<EmailOtpVerificationResult> VerifyOtpAsync(
        string email,
        string otp,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(otp) ||
            otp.Length != _settings.Length ||
            !otp.All(char.IsAsciiDigit))
        {
            return EmailOtpVerificationResult.InvalidOrExpired;
        }

        var user = await _userManager.FindByEmailAsync(
            email.Trim());

        if (user == null ||
            !user.IsActive ||
            !user.EmailConfirmed)
        {
            return EmailOtpVerificationResult.AccountUnavailable;
        }

        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.Serializable,
                cancellationToken);

        var now = DateTime.UtcNow;

        var emailOtp = await _context.EmailOtps
            .Where(x => x.UserId == user.Id)
            .OrderByDescending(x => x.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

        if (emailOtp == null ||
            emailOtp.UsedAtUtc != null ||
            emailOtp.RevokedAtUtc != null ||
            emailOtp.ExpiresAtUtc <= now)
        {
            await transaction.RollbackAsync(cancellationToken);

            return EmailOtpVerificationResult.InvalidOrExpired;
        }

        if (emailOtp.FailedAttempts >= emailOtp.MaxAttempts)
        {
            emailOtp.RevokedAtUtc = now;

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return EmailOtpVerificationResult.TooManyAttempts;
        }

        var submittedHash = HashOtp(otp);

        var expectedBytes = Convert.FromHexString(
            emailOtp.OtpHash);

        var submittedBytes = Convert.FromHexString(
            submittedHash);

        if (!CryptographicOperations.FixedTimeEquals(
            expectedBytes,
            submittedBytes))
        {
            emailOtp.FailedAttempts++;

            if (emailOtp.FailedAttempts >= emailOtp.MaxAttempts)
            {
                emailOtp.RevokedAtUtc = now;
            }

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return emailOtp.FailedAttempts >= emailOtp.MaxAttempts
                ? EmailOtpVerificationResult.TooManyAttempts
                : EmailOtpVerificationResult.InvalidOrExpired;
        }

        emailOtp.UsedAtUtc = now;

        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return EmailOtpVerificationResult.Success;
    }

    private string HashOtp(string otp)
    {
        using var hmac = new HMACSHA256(_hashingKey);

        var hash = hmac.ComputeHash(
            Encoding.UTF8.GetBytes(otp));

        return Convert.ToHexString(hash);
    }
}
