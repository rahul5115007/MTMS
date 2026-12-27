namespace MTMS.Application.Interfaces;

public interface IMfaRecoveryCodeService
{
    Task<IReadOnlyList<string>> GenerateAsync(
        string userId,
        int numberOfCodes = 10,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<string>?> RegenerateAsync(
        string userId,
        string authenticatorCode,
        CancellationToken cancellationToken = default);

    Task<bool> RedeemAsync(
        string userId,
        string code,
        CancellationToken cancellationToken = default);

    Task<bool> RedeemAndConsumeChallengeAsync(
    string userId,
    string code,
    string challengeToken,
    CancellationToken cancellationToken = default);

    Task<int> GetRemainingCountAsync(
        string userId,
        CancellationToken cancellationToken = default);
}