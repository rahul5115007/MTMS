
namespace MTMS.Application.Interfaces;

public interface ITotpReplayProtectionService
{
    Task<bool> TryAcceptAsync(
        string userId,
        long timeStep,
        CancellationToken cancellationToken = default);
}
