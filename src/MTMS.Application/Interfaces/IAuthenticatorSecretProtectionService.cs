namespace MTMS.Application.Interfaces;

public interface IAuthenticatorSecretProtectionService
{
    string Protect(string secret);

    string Unprotect(string protectedSecret);
}