using Microsoft.AspNetCore.Identity;

using MTMS.Application.Interfaces;
using MTMS.Infrastructure.Configuration;
using MTMS.Infrastructure.Identity;

using Microsoft.Extensions.Options;

namespace MTMS.Infrastructure.Services;

public class MfaEnrollmentService : IMfaEnrollmentService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IAuthenticatorService _authenticatorService;
    private readonly IAuthenticatorSecretStore _secretStore;
    private readonly MfaSettings _settings;

    public MfaEnrollmentService(
        UserManager<ApplicationUser> userManager,
        IAuthenticatorService authenticatorService,
        IAuthenticatorSecretStore secretStore,
        IOptions<MfaSettings> settings)
    {
        _userManager = userManager;
        _authenticatorService = authenticatorService;
        _secretStore = secretStore;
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

        await _secretStore.StorePendingAsync(userId, secret, cancellationToken);

        return _authenticatorService.GenerateSetupUri(
            email,
            secret,
            _settings.Issuer);
    }

    public async Task<bool> ConfirmEnrollmentAsync(
        string userId,
        string code,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId);

        if (user is null || !user.IsActive || !user.EmailConfirmed)
            return false;

        if (user.TwoFactorEnabled)
            return false;

        var pendingSecret =
            await _secretStore.GetPendingAsync(userId, cancellationToken);

        if (string.IsNullOrWhiteSpace(pendingSecret))
            return false;

        if (!_authenticatorService.VerifyCode(pendingSecret, code))
            return false;

        await _secretStore.StoreAsync(
            userId,
            pendingSecret,
            cancellationToken);

        var result = await _userManager.SetTwoFactorEnabledAsync(
            user,
            true);

        if (!result.Succeeded)
        {
            await _secretStore.RemoveAsync(userId, cancellationToken);
            throw new InvalidOperationException(
                "Unable to enable authenticator MFA.");
        }

        await _secretStore.RemovePendingAsync(userId, cancellationToken);

        return true;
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

        if (user is null || !user.TwoFactorEnabled)
            return false;

        var secret = await _secretStore.GetAsync(
            userId,
            cancellationToken);

        if (string.IsNullOrWhiteSpace(secret) ||
            !_authenticatorService.VerifyCode(secret, code))
        {
            return false;
        }

        var result = await _userManager.SetTwoFactorEnabledAsync(
            user,
            false);

        if (!result.Succeeded)
            return false;

        await _secretStore.RemoveAsync(userId, cancellationToken);
        await _secretStore.RemovePendingAsync(userId, cancellationToken);

        return true;
    }
}