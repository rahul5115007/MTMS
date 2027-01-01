
using System.Data;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using MTMS.API.Configuration;
using MTMS.Infrastructure.Data;
using MTMS.Infrastructure.Identity;

namespace MTMS.API.Services;

public class RefreshTokenService : IRefreshTokenService
{
    private readonly MTMSDbContext _dbContext;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly JwtSettings _jwtSettings;
    private readonly ILogger<RefreshTokenService> _logger;

    public RefreshTokenService(
        MTMSDbContext dbContext,
        UserManager<ApplicationUser> userManager,
        IOptions<JwtSettings> jwtOptions,
        ILogger<RefreshTokenService> logger)
    {
        _dbContext = dbContext;
        _userManager = userManager;
        _jwtSettings = jwtOptions.Value;
        _logger = logger;
    }

    public async Task<RefreshTokenResult> CreateAsync(
        string userId,
        Guid? familyId = null)
    {
        var rawToken = GenerateRefreshToken();
        var tokenHash = HashToken(rawToken);

        var now = DateTime.UtcNow;

        var refreshToken = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            TokenHash = tokenHash,
            FamilyId = familyId ?? Guid.NewGuid(),
            CreatedAtUtc = now,
            ExpiresAtUtc = now.AddDays(
                _jwtSettings.RefreshTokenExpirationDays)
        };

        _dbContext.RefreshTokens.Add(refreshToken);

        await _dbContext.SaveChangesAsync();

        return new RefreshTokenResult(
    rawToken,
    refreshToken.ExpiresAtUtc,
    refreshToken.FamilyId);
    }

    public async Task<Guid?> GetFamilyIdAsync(
    string refreshToken)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
            return null;

        var tokenHash = HashToken(refreshToken);

        return await _dbContext.RefreshTokens
            .AsNoTracking()
            .Where(token => token.TokenHash == tokenHash)
            .Select(token => (Guid?)token.FamilyId)
            .SingleOrDefaultAsync();
    }
    public async Task<RefreshTokenRotationResult> RotateAsync(
        string refreshToken)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return new RefreshTokenRotationResult(
                RefreshTokenStatus.Invalid);
        }

        var tokenHash = HashToken(refreshToken);

        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable);

        var existingToken = await _dbContext.RefreshTokens
            .SingleOrDefaultAsync(
                token => token.TokenHash == tokenHash);

        if (existingToken == null)
        {
            await transaction.CommitAsync();

            return new RefreshTokenRotationResult(
                RefreshTokenStatus.Invalid);
        }

        // Detect reuse of a token that was already rotated.
        if (existingToken.RevokedAtUtc.HasValue)
        {
            if (!string.IsNullOrWhiteSpace(
                    existingToken.ReplacedByTokenHash))
            {
                await RevokeFamilyAsync(
                    existingToken.FamilyId);

                await _dbContext.SaveChangesAsync();

                _logger.LogWarning(
                    "Refresh token reuse detected. Family {FamilyId} revoked.",
                    existingToken.FamilyId);

                await transaction.CommitAsync();

                return new RefreshTokenRotationResult(
                    RefreshTokenStatus.ReuseDetected);
            }

            await transaction.CommitAsync();

            return new RefreshTokenRotationResult(
                RefreshTokenStatus.Invalid);
        }

        var now = DateTime.UtcNow;

        // Reject expired refresh tokens.
        if (existingToken.ExpiresAtUtc <= now)
        {
            existingToken.RevokedAtUtc = now;

            await _dbContext.SaveChangesAsync();
            await transaction.CommitAsync();

            return new RefreshTokenRotationResult(
                RefreshTokenStatus.Invalid);
        }

        // Verify that the account still exists and is active.
        var user = await _userManager.FindByIdAsync(
            existingToken.UserId);

        if (user == null || !user.IsActive)
        {
            await RevokeFamilyAsync(existingToken.FamilyId);

            await _dbContext.SaveChangesAsync();
            await transaction.CommitAsync();

            return new RefreshTokenRotationResult(
                RefreshTokenStatus.Invalid);
        }

        // Generate the replacement refresh token.
        var newRawToken = GenerateRefreshToken();
        var newTokenHash = HashToken(newRawToken);

        var newToken = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = existingToken.UserId,
            TokenHash = newTokenHash,
            FamilyId = existingToken.FamilyId,
            CreatedAtUtc = now,
            ExpiresAtUtc = now.AddDays(
                _jwtSettings.RefreshTokenExpirationDays)
        };

        // Revoke the old token and link it to the replacement.
        existingToken.RevokedAtUtc = now;
        existingToken.ReplacedByTokenHash = newTokenHash;

        _dbContext.RefreshTokens.Add(newToken);

        await _dbContext.SaveChangesAsync();
        await transaction.CommitAsync();

        return new RefreshTokenRotationResult(
    RefreshTokenStatus.Success,
    existingToken.UserId,
    new RefreshTokenResult(
        newRawToken,
        newToken.ExpiresAtUtc,
        newToken.FamilyId));
    }

    public async Task RevokeAsync(string refreshToken)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return;
        }

        var tokenHash = HashToken(refreshToken);

        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable);

        var existingToken = await _dbContext.RefreshTokens
            .SingleOrDefaultAsync(
                token => token.TokenHash == tokenHash);

        if (existingToken == null)
        {
            await transaction.CommitAsync();
            return;
        }

        // Logout revokes the entire login session family.
        await RevokeFamilyAsync(existingToken.FamilyId);

        await _dbContext.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    private async Task RevokeFamilyAsync(Guid familyId)
    {
        var activeTokens = await _dbContext.RefreshTokens
            .Where(token =>
                token.FamilyId == familyId &&
                token.RevokedAtUtc == null)
            .ToListAsync();

        var now = DateTime.UtcNow;

        foreach (var token in activeTokens)
        {
            token.RevokedAtUtc = now;
        }
    }

    private static string GenerateRefreshToken()
    {
        var randomBytes = RandomNumberGenerator.GetBytes(64);

        return WebEncoders.Base64UrlEncode(randomBytes);
    }

    private static string HashToken(string token)
    {
        var tokenBytes = Encoding.UTF8.GetBytes(token);

        var hashBytes = SHA256.HashData(tokenBytes);

        return Convert.ToHexString(hashBytes);
    }
}
