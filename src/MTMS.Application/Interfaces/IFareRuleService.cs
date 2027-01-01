using MTMS.Domain.Entities;

namespace MTMS.Application.Interfaces;

public interface IFareRuleService
{
    Task<List<FareRule>> GetRulesByPolicyAsync(
        int farePolicyId,
        CancellationToken cancellationToken = default);

    Task<FareRule?> GetRuleByIdAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task AddRuleAsync(
        FareRule rule,
        CancellationToken cancellationToken = default);

    Task UpdateRuleAsync(
        FareRule rule,
        CancellationToken cancellationToken = default);

    Task DeleteRuleAsync(
        int id,
        CancellationToken cancellationToken = default);
}