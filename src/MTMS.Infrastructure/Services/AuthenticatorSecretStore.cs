using Microsoft.AspNetCore.Identity;

using MTMS.Application.Interfaces;
using MTMS.Infrastructure.Identity;

namespace MTMS.Infrastructure.Services;

public class AuthenticatorSecretStore : IAuthenticatorSecretStore
{
    private const string Provider = "MTMS";
    private const string TokenName = "AuthenticatorSecret";

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IAuthenticatorSecretProtectionService _protectionService;

    public AuthenticatorSecretStore(
        UserManager<ApplicationUser> userManager,
        IAuthenticatorSecretProtectionService protectionService)
    {
        _userManager = userManager;
        _protectionService = protectionService;
    }

    public async Task StoreAsync(
        string userId,
        string secret,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        ArgumentException.ThrowIfNullOrWhiteSpace(secret);

        var user = await _userManager.FindByIdAsync(userId);

        if (user is null)
        {
            throw new InvalidOperationException(
                "User was not found.");
        }

        var protectedSecret = _protectionService.Protect(secret);

        var result = await _userManager.SetAuthenticationTokenAsync(
            user,
            Provider,
            TokenName,
            protectedSecret);

        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                "Unable to store authenticator secret.");
        }
    }

    public async Task<string?> GetAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);

        var user = await _userManager.FindByIdAsync(userId);

        if (user is null)
            return null;

        var protectedSecret =
            await _userManager.GetAuthenticationTokenAsync(
                user,
                Provider,
                TokenName);

        if (string.IsNullOrWhiteSpace(protectedSecret))
            return null;

        return _protectionService.Unprotect(protectedSecret);
    }

    public async Task RemoveAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);

        var user = await _userManager.FindByIdAsync(userId);

        if (user is null)
            return;

        var result = await _userManager.RemoveAuthenticationTokenAsync(
            user,
            Provider,
            TokenName);

        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                "Unable to remove authenticator secret.");
        }
    }

    public async Task StorePendingAsync(
    string userId,
    string secret,
    CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        ArgumentException.ThrowIfNullOrWhiteSpace(secret);

        var user = await _userManager.FindByIdAsync(userId)
            ?? throw new InvalidOperationException("User was not found.");

        var protectedSecret = _protectionService.Protect(secret);

        var result = await _userManager.SetAuthenticationTokenAsync(
            user,
            Provider,
            "PendingAuthenticatorSecret",
            protectedSecret);

        if (!result.Succeeded)
            throw new InvalidOperationException(
                "Unable to store pending authenticator secret.");
    }

    public async Task<string?> GetPendingAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);

        var user = await _userManager.FindByIdAsync(userId);

        if (user is null)
            return null;

        var protectedSecret =
            await _userManager.GetAuthenticationTokenAsync(
                user,
                Provider,
                "PendingAuthenticatorSecret");

        if (string.IsNullOrWhiteSpace(protectedSecret))
            return null;

        return _protectionService.Unprotect(protectedSecret);
    }

    public async Task RemovePendingAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);

        var user = await _userManager.FindByIdAsync(userId);

        if (user is null)
            return;

        var result = await _userManager.RemoveAuthenticationTokenAsync(
            user,
            Provider,
            "PendingAuthenticatorSecret");

        if (!result.Succeeded)
            throw new InvalidOperationException(
                "Unable to remove pending authenticator secret.");
    }
}