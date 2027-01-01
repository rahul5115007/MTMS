using MTMS.Domain.Entities;

namespace MTMS.Application.Interfaces;

public interface IUserLoginHistoryService
{
    Task RecordAsync(
        UserLoginHistory history,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<UserLoginHistory>> GetUserHistoryAsync(
        string userId,
        int take = 20,
        CancellationToken cancellationToken = default);
}