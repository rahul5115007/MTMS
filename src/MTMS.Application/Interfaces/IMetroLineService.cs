using MTMS.Domain.Entities;

namespace MTMS.Application.Interfaces;

public interface IMetroLineService
{
    Task<List<MetroLine>> GetAllLinesAsync();

    Task<MetroLine?> GetLineByIdAsync(int id);

    Task AddLineAsync(MetroLine metroLine);

    Task UpdateLineAsync(MetroLine metroLine);

    Task DeactivateLineAsync(int id);

    Task<List<MetroLine>> SearchLinesAsync(string searchTerm);
}