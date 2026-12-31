
namespace MTMS.Application.Interfaces;

public interface IMfaEnrollmentService
{
    Task<string> BeginEnrollmentAsync(
        string userId,
        string email,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<string>?> ConfirmEnrollmentAsync(
        string userId,
        string code,
        CancellationToken cancellationToken = default);

    Task<bool> IsEnabledAsync(
        string userId,
        CancellationToken cancellationToken = default);

    Task<bool> DisableAsync(
        string userId,
        string code,
        CancellationToken cancellationToken = default);
}
