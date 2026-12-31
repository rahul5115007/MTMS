
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

using MTMS.Application.Interfaces;
using MTMS.Infrastructure.Configuration;
using MTMS.Infrastructure.Data;
using MTMS.Infrastructure.Identity;

namespace MTMS.Infrastructure.Services;

public class MfaEnrollmentService : IMfaEnrollmentService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IAuthenticatorService _authenticatorService;
    private readonly IAuthenticatorSecretStore _secretStore;
    private readonly ITotpReplayProtectionService _totpReplayProtectionService;
    private readonly MTMSDbContext _context;
    private readonly MfaSettings _settings;

    public MfaEnrollmentService(
        UserManager<ApplicationUser> userManager,
        IAuthenticatorService authenticatorService,
        IAuthenticatorSecretStore secretStore,
        ITotpReplayProtectionService totpReplayProtectionService,
        MTMSDbContext context,
        IOptions<MfaSettings> settings)
    {
        _userManager = userManager;
        _authenticatorService = authenticatorService;
        _secretStore = secretStore;
        _totpReplayProtectionService = totpReplayProtectionService;
        _context = context;
        _settings = settings.Value;
    }

    public async Task<string> BeginEnrollmentAsync(
        string userId,
        string email,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId);

        if (user is null || !user.IsActive || !user.EmailConfirmed)
        {
            throw new InvalidOperationException(
                "User is not eligible for MFA enrollment.");
        }

        if (user.TwoFactorEnabled)
        {
            throw new InvalidOperationException(
                "Authenticator MFA is already enabled.");
        }

        var secret = _authenticatorService.GenerateSecret();

        await _secretStore.StorePendingAsync(
            userId,
            secret,
            cancellationToken);

        return _authenticatorService.GenerateSetupUri(
            email,
            secret,
            _settings.Issuer);
    }

    public async Task<IReadOnlyList<string>?> ConfirmEnrollmentAsync(
        string userId,
        string code,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId);

        if (user is null ||
            !user.IsActive ||
            !user.EmailConfirmed ||
            user.TwoFactorEnabled)
        {
            return null;
        }

        var pendingSecret =
            await _secretStore.GetPendingAsync(
                userId,
                cancellationToken);

        if (string.IsNullOrWhiteSpace(pendingSecret))
            return null;

        var matchingTimeStep =
            _authenticatorService.GetMatchingTimeStep(
                pendingSecret,
                code);

        if (!matchingTimeStep.HasValue)
            return null;

        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                cancellationToken);

        var accepted =
            await _totpReplayProtectionService.TryAcceptAsync(
                userId,
                matchingTimeStep.Value,
                cancellationToken);

        if (!accepted)
            return null;

        await _secretStore.StoreAsync(
            userId,
            pendingSecret,
            cancellationToken);

        var enableResult =
            await _userManager.SetTwoFactorEnabledAsync(
                user,
                true);

        if (!enableResult.Succeeded)
        {
            throw new InvalidOperationException(
                "Unable to enable authenticator MFA.");
        }

        var recoveryCodes =
            await _userManager.GenerateNewTwoFactorRecoveryCodesAsync(
                user,
                10);

        if (recoveryCodes is null)
        {
            throw new InvalidOperationException(
                "Unable to generate MFA recovery codes.");
        }

        await _secretStore.RemovePendingAsync(
            userId,
            cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return recoveryCodes.ToList();
    }

    public async Task<bool> IsEnabledAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId);

        return user?.TwoFactorEnabled == true;
    }

    public async Task<bool> DisableAsync(
        string userId,
        string code,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId);

        if (user is null ||
            !user.IsActive ||
            !user.EmailConfirmed ||
            !user.TwoFactorEnabled)
        {
            return false;
        }

        var secret = await _secretStore.GetAsync(
            userId,
            cancellationToken);

        if (string.IsNullOrWhiteSpace(secret))
            return false;

        var matchingTimeStep =
            _authenticatorService.GetMatchingTimeStep(
                secret,
                code);

        if (!matchingTimeStep.HasValue)
            return false;

        var accepted =
            await _totpReplayProtectionService.TryAcceptAsync(
                userId,
                matchingTimeStep.Value,
                cancellationToken);

        if (!accepted)
            return false;

        var result = await _userManager.SetTwoFactorEnabledAsync(
            user,
            false);

        if (!result.Succeeded)
            return false;

        await _secretStore.RemoveAsync(
            userId,
            cancellationToken);

        await _secretStore.RemovePendingAsync(
            userId,
            cancellationToken);

        return true;
    }
}
