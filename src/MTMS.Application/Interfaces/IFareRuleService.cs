using MTMS.Domain.Entities;

namespace MTMS.Application.Interfaces;

public interface IFareRuleService
{
    Task<List<FareRule>> GetRulesByPolicyAsync(int farePolicyId);

    Task<FareRule?> GetRuleByIdAsync(int id);

    Task AddRuleAsync(FareRule rule);

    Task UpdateRuleAsync(FareRule rule);

    Task DeleteRuleAsync(int id);
}