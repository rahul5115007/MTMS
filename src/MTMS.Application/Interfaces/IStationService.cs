
using MTMS.Domain.Entities;

namespace MTMS.Application.Interfaces;

public interface IStationService
{
    Task<List<Station>> GetAllStationsAsync(
        CancellationToken cancellationToken = default);

    Task<Station?> GetStationByIdAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task AddStationAsync(
        Station station,
        CancellationToken cancellationToken = default);

    Task UpdateStationAsync(
        Station station,
        CancellationToken cancellationToken = default);

    Task DeactivateStationAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<List<Station>> SearchStationsAsync(
        string searchTerm,
        CancellationToken cancellationToken = default);
}
