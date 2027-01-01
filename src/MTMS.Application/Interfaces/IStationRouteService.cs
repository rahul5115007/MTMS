
using MTMS.Domain.Entities;

namespace MTMS.Application.Interfaces;

public interface IStationRouteService
{
    Task<List<StationRoute>> GetAllRoutesAsync(
        CancellationToken cancellationToken = default);

    Task<StationRoute?> GetRouteByIdAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task AddRouteAsync(
        StationRoute route,
        CancellationToken cancellationToken = default);

    Task UpdateRouteAsync(
        StationRoute route,
        CancellationToken cancellationToken = default);

    Task DeactivateRouteAsync(
        int id,
        CancellationToken cancellationToken = default);
}
