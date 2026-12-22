
using MTMS.Domain.Entities;

namespace MTMS.Application.Interfaces;

public interface IStationLineService
{
    Task<List<Station>> GetAllStationsWithLinesAsync();

    Task<Station?> GetStationWithLinesAsync(int stationId);

    Task AssignLinesToStationAsync(
        int stationId,
        List<int> metroLineIds);

    Task<List<Station>> GetStationsByLineAsync(int metroLineId);

    Task<List<Station>> GetInterchangeStationsAsync();
}
