
namespace MTMS.Application.Interfaces;

public interface IMfaLoginChallengeService
{
    Task<(string Token, DateTime ExpiresAtUtc)> CreateAsync(
        string userId,
        CancellationToken cancellationToken = default);

    Task<string?> FindUserIdAsync(
        string token,
        CancellationToken cancellationToken = default);

    Task<bool> IsValidAsync(
        string userId,
        string token,
        CancellationToken cancellationToken = default);

    Task RecordFailedAttemptAsync(
        string userId,
        string token,
        CancellationToken cancellationToken = default);

    Task<bool> ConsumeAsync(
        string userId,
        string token,
        CancellationToken cancellationToken = default);
}
