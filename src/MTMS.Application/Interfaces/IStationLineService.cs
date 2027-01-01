
using MTMS.Domain.Entities;

namespace MTMS.Application.Interfaces;

public interface IStationLineService
{
    Task<List<Station>> GetAllStationsWithLinesAsync(
        CancellationToken cancellationToken = default);

    Task<Station?> GetStationWithLinesAsync(
        int stationId,
        CancellationToken cancellationToken = default);

    Task AssignLinesToStationAsync(
        int stationId,
        List<int> metroLineIds,
        CancellationToken cancellationToken = default);

    Task<List<Station>> GetStationsByLineAsync(
        int metroLineId,
        CancellationToken cancellationToken = default);

    Task<List<Station>> GetInterchangeStationsAsync(
        CancellationToken cancellationToken = default);
}
