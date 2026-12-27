
namespace MTMS.Application.Interfaces;

public interface IAuthenticatorService
{
    string GenerateSecret();

    string GenerateSetupUri(
        string email,
        string secret,
        string issuer);

    bool VerifyCode(
        string secret,
        string code);

    long? GetMatchingTimeStep(
        string secret,
        string code);
}
