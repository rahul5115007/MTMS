using MTMS.Domain.Entities;

namespace MTMS.Application.Interfaces;

public interface IStationRouteService
{
    Task<List<StationRoute>> GetAllRoutesAsync();

    Task<StationRoute?> GetRouteByIdAsync(int id);

    Task AddRouteAsync(StationRoute route);

    Task UpdateRouteAsync(StationRoute route);

    Task DeactivateRouteAsync(int id);
}