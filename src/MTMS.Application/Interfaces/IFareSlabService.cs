using MTMS.Domain.Entities;

namespace MTMS.Application.Interfaces;

public interface IFareSlabService
{
    Task<List<FareSlab>> GetSlabsByPolicyAsync(int farePolicyId);

    Task<FareSlab?> GetSlabByIdAsync(int id);

    Task AddSlabAsync(FareSlab slab);

    Task UpdateSlabAsync(FareSlab slab);

    Task DeleteSlabAsync(int id);
}