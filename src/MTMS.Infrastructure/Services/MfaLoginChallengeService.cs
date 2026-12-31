
using System.Security.Cryptography;
using System.Text;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

using MTMS.Application.Interfaces;
using MTMS.Infrastructure.Configuration;
using MTMS.Infrastructure.Data;
using MTMS.Infrastructure.Identity;

namespace MTMS.Infrastructure.Services;

public class MfaLoginChallengeService : IMfaLoginChallengeService
{
    private readonly MTMSDbContext _context;
    private readonly MfaSettings _settings;

    public MfaLoginChallengeService(
        MTMSDbContext context,
        IOptions<MfaSettings> settings)
    {
        _context = context;
        _settings = settings.Value;
    }

    public async Task<(string Token, DateTime ExpiresAtUtc)> CreateAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;

        var rawToken = Convert.ToBase64String(
                RandomNumberGenerator.GetBytes(32))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');

        var tokenHash = ComputeHash(rawToken);

        var expiresAt = now.AddMinutes(
            _settings.ChallengeExpiryMinutes);

        var challenge = new MfaLoginChallenge
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            TokenHash = tokenHash,
            CreatedAtUtc = now,
            ExpiresAtUtc = expiresAt,
            FailedAttempts = 0,
            MaxAttempts = _settings.ChallengeMaxAttempts
        };

        _context.MfaLoginChallenges.Add(challenge);

        await _context.SaveChangesAsync(cancellationToken);

        return (rawToken, expiresAt);
    }

    public async Task<string?> FindUserIdAsync(
        string token,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(token))
            return null;

        var tokenHash = ComputeHash(token);
        var now = DateTime.UtcNow;

        return await _context.MfaLoginChallenges
            .AsNoTracking()
            .Where(challenge =>
                challenge.TokenHash == tokenHash &&
                challenge.ExpiresAtUtc > now &&
                challenge.ConsumedAtUtc == null &&
                challenge.FailedAttempts < challenge.MaxAttempts)
            .Select(challenge => challenge.UserId)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<bool> IsValidAsync(
        string userId,
        string token,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(token))
            return false;

        var tokenHash = ComputeHash(token);
        var now = DateTime.UtcNow;

        return await _context.MfaLoginChallenges
            .AsNoTracking()
            .AnyAsync(challenge =>
                challenge.UserId == userId &&
                challenge.TokenHash == tokenHash &&
                challenge.ExpiresAtUtc > now &&
                challenge.ConsumedAtUtc == null &&
                challenge.FailedAttempts < challenge.MaxAttempts,
                cancellationToken);
    }

    public async Task RecordFailedAttemptAsync(
        string userId,
        string token,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(token))
            return;

        var tokenHash = ComputeHash(token);
        var now = DateTime.UtcNow;

        await _context.MfaLoginChallenges
            .Where(challenge =>
                challenge.UserId == userId &&
                challenge.TokenHash == tokenHash &&
                challenge.ExpiresAtUtc > now &&
                challenge.ConsumedAtUtc == null &&
                challenge.FailedAttempts < challenge.MaxAttempts)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(
                    challenge => challenge.FailedAttempts,
                    challenge => challenge.FailedAttempts + 1),
                cancellationToken);
    }

    public async Task<bool> ConsumeAsync(
        string userId,
        string token,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(token))
            return false;

        var tokenHash = ComputeHash(token);
        var now = DateTime.UtcNow;

        var affectedRows = await _context.MfaLoginChallenges
            .Where(challenge =>
                challenge.UserId == userId &&
                challenge.TokenHash == tokenHash &&
                challenge.ExpiresAtUtc > now &&
                challenge.ConsumedAtUtc == null &&
                challenge.FailedAttempts < challenge.MaxAttempts)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(
                    challenge => challenge.ConsumedAtUtc,
                    now),
                cancellationToken);

        return affectedRows == 1;
    }

    private static string ComputeHash(string token)
    {
        var hash = SHA256.HashData(
            Encoding.UTF8.GetBytes(token));

        return Convert.ToHexString(hash);
    }

    public async Task<bool> TryAcceptTotpAndConsumeAsync(
    string userId,
    string challengeToken,
    long timeStep,
    CancellationToken cancellationToken = default)
{
    if (string.IsNullOrWhiteSpace(userId) ||
        string.IsNullOrWhiteSpace(challengeToken))
    {
        return false;
    }

    await using var transaction =
        await _context.Database.BeginTransactionAsync(
            cancellationToken);

    var tokenHash = ComputeHash(challengeToken);
    var now = DateTime.UtcNow;

    // First verify and consume the challenge atomically.
    var consumedRows = await _context.MfaLoginChallenges
        .Where(challenge =>
            challenge.UserId == userId &&
            challenge.TokenHash == tokenHash &&
            challenge.ExpiresAtUtc > now &&
            challenge.ConsumedAtUtc == null &&
            challenge.FailedAttempts < challenge.MaxAttempts)
        .ExecuteUpdateAsync(
            setters => setters.SetProperty(
                challenge => challenge.ConsumedAtUtc,
                now),
            cancellationToken);

    if (consumedRows != 1)
        return false;

    // Then atomically accept the TOTP time-step.
    var acceptedRows = await _context.Users
        .Where(user =>
            user.Id == userId &&
            (user.LastUsedTotpStep == null ||
             user.LastUsedTotpStep < timeStep))
        .ExecuteUpdateAsync(
            setters => setters.SetProperty(
                user => user.LastUsedTotpStep,
                (long?)timeStep),
            cancellationToken);

    if (acceptedRows != 1)
        return false;

    await transaction.CommitAsync(cancellationToken);

    return true;
}
}
