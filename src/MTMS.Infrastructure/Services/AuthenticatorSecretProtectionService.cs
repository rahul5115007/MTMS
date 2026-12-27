using Microsoft.AspNetCore.DataProtection;

using MTMS.Application.Interfaces;

namespace MTMS.Infrastructure.Services;

public class AuthenticatorSecretProtectionService
    : IAuthenticatorSecretProtectionService
{
    private readonly IDataProtector _protector;

    public AuthenticatorSecretProtectionService(
        IDataProtectionProvider provider)
    {
        _protector = provider.CreateProtector(
            "MTMS.AuthenticatorSecret.v1");
    }

    public string Protect(string secret)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(secret);

        return _protector.Protect(secret);
    }

    public string Unprotect(string protectedSecret)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(protectedSecret);

        return _protector.Unprotect(protectedSecret);
    }
}