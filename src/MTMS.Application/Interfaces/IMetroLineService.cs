
using MTMS.Domain.Entities;

namespace MTMS.Application.Interfaces;

public interface IMetroLineService
{
    Task<List<MetroLine>> GetAllLinesAsync(
        CancellationToken cancellationToken = default);

    Task<MetroLine?> GetLineByIdAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task AddLineAsync(
        MetroLine metroLine,
        CancellationToken cancellationToken = default);

    Task UpdateLineAsync(
        MetroLine metroLine,
        CancellationToken cancellationToken = default);

    Task DeactivateLineAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<List<MetroLine>> SearchLinesAsync(
        string searchTerm,
        CancellationToken cancellationToken = default);
}
