
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

using MTMS.Application.Interfaces;
using MTMS.Infrastructure.Data;
using MTMS.Infrastructure.Identity;

namespace MTMS.Infrastructure.Services;

public class MfaRecoveryCodeService : IMfaRecoveryCodeService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IAuthenticatorService _authenticatorService;
    private readonly IAuthenticatorSecretStore _secretStore;
    private readonly MTMSDbContext _context;
    private readonly IMfaLoginChallengeService _mfaLoginChallengeService;

    private readonly ITotpReplayProtectionService _totpReplayProtectionService;

    public MfaRecoveryCodeService(
        UserManager<ApplicationUser> userManager,
        IAuthenticatorService authenticatorService,
        IAuthenticatorSecretStore secretStore,
        MTMSDbContext context,
        ITotpReplayProtectionService totpReplayProtectionService,
        IMfaLoginChallengeService mfaLoginChallengeService)
    {
        _userManager = userManager;
        _authenticatorService = authenticatorService;
        _secretStore = secretStore;
        _context = context;
        _mfaLoginChallengeService = mfaLoginChallengeService;
        _totpReplayProtectionService = totpReplayProtectionService;
    }

    public async Task<IReadOnlyList<string>> GenerateAsync(
        string userId,
        int numberOfCodes = 10,
        CancellationToken cancellationToken = default)
    {
        if (numberOfCodes < 1 || numberOfCodes > 20)
        {
            throw new ArgumentOutOfRangeException(
                nameof(numberOfCodes),
                "Recovery codes must be between 1 and 20.");
        }

        var user = await _userManager.FindByIdAsync(userId);

        if (user is null || !user.IsActive || !user.TwoFactorEnabled)
        {
            throw new InvalidOperationException(
                "User must have active authenticator MFA.");
        }

        var codes = await _userManager
            .GenerateNewTwoFactorRecoveryCodesAsync(
                user,
                numberOfCodes);

        if (codes is null)
        {
            throw new InvalidOperationException(
                "Unable to generate recovery codes.");
        }

        return codes.ToList();
    }

    public async Task<bool> RedeemAsync(
        string userId,
        string code,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(code))
            return false;

        var user = await _userManager.FindByIdAsync(userId);

        if (user is null ||
            !user.IsActive ||
            !user.EmailConfirmed ||
            !user.TwoFactorEnabled)
        {
            return false;
        }

        var result = await _userManager
            .RedeemTwoFactorRecoveryCodeAsync(user, code.Trim());

        return result.Succeeded;
    }

    public async Task<bool> RedeemAndConsumeChallengeAsync(
        string userId,
        string code,
        string challengeToken,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(code) ||
            string.IsNullOrWhiteSpace(challengeToken))
        {
            return false;
        }

        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                cancellationToken);

        var challengeValid =
            await _mfaLoginChallengeService.IsValidAsync(
                userId,
                challengeToken,
                cancellationToken);

        if (!challengeValid)
            return false;

        var user = await _userManager.FindByIdAsync(userId);

        if (user is null ||
            !user.IsActive ||
            !user.EmailConfirmed ||
            !user.TwoFactorEnabled)
        {
            return false;
        }

        var redemptionResult = await _userManager
            .RedeemTwoFactorRecoveryCodeAsync(
                user,
                code.Trim());

        if (!redemptionResult.Succeeded)
            return false;

        var challengeConsumed =
            await _mfaLoginChallengeService.ConsumeAsync(
                userId,
                challengeToken,
                cancellationToken);

        if (!challengeConsumed)
            return false;

        await transaction.CommitAsync(cancellationToken);

        return true;
    }

    public async Task<int> GetRemainingCountAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId);

        if (user is null || !user.TwoFactorEnabled)
            return 0;

        return await _userManager.CountRecoveryCodesAsync(user);
    }

    public async Task<IReadOnlyList<string>?> RegenerateAsync(
    string userId,
    string authenticatorCode,
    CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(authenticatorCode))
            return null;

        var user = await _userManager.FindByIdAsync(userId);

        if (user is null ||
            !user.IsActive ||
            !user.EmailConfirmed ||
            !user.TwoFactorEnabled)
        {
            return null;
        }

        var secret = await _secretStore.GetAsync(
            userId,
            cancellationToken);

        if (string.IsNullOrWhiteSpace(secret))
            return null;

        var matchingTimeStep =
            _authenticatorService.GetMatchingTimeStep(
                secret,
                authenticatorCode);

        if (!matchingTimeStep.HasValue)
            return null;

        var accepted =
            await _totpReplayProtectionService.TryAcceptAsync(
                userId,
                matchingTimeStep.Value,
                cancellationToken);

        if (!accepted)
            return null;

        return await GenerateAsync(
            userId,
            10,
            cancellationToken);
    }
}
