
using MTMS.Domain.Entities;

namespace MTMS.Application.Interfaces;

public interface IFareSlabService
{
    Task<List<FareSlab>> GetSlabsByPolicyAsync(
        int farePolicyId,
        CancellationToken cancellationToken = default);

    Task<FareSlab?> GetSlabByIdAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task AddSlabAsync(
        FareSlab slab,
        CancellationToken cancellationToken = default);

    Task UpdateSlabAsync(
        FareSlab slab,
        CancellationToken cancellationToken = default);

    Task DeleteSlabAsync(
        int id,
        CancellationToken cancellationToken = default);
}
