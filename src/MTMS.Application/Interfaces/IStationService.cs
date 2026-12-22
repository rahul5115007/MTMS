using MTMS.Domain.Entities;

namespace MTMS.Application.Interfaces;

public interface IStationService
{
    Task<List<Station>> GetAllStationsAsync();

    Task<Station?> GetStationByIdAsync(int id);

    Task AddStationAsync(Station station);

    Task UpdateStationAsync(Station station);

    Task DeactivateStationAsync(int id);

    Task<List<Station>> SearchStationsAsync(string searchTerm);
}