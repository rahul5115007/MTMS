
using MTMS.Domain.Models;

namespace MTMS.Application.Interfaces;

public interface IRouteCalculationService
{
    Task<RouteResult?> CalculateShortestRouteAsync(
        int originStationId,
        int destinationStationId,
        CancellationToken cancellationToken = default);
}
