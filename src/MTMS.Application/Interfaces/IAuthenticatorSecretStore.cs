namespace MTMS.Application.Interfaces;

public interface IAuthenticatorSecretStore
{
    Task StoreAsync(
        string userId,
        string secret,
        CancellationToken cancellationToken = default);

    Task<string?> GetAsync(
        string userId,
        CancellationToken cancellationToken = default);

    Task RemoveAsync(
        string userId,
        CancellationToken cancellationToken = default);

    Task StorePendingAsync(
        string userId,
        string secret,
        CancellationToken cancellationToken = default);

    Task<string?> GetPendingAsync(
        string userId,
        CancellationToken cancellationToken = default);

    Task RemovePendingAsync(
        string userId,
        CancellationToken cancellationToken = default);
}