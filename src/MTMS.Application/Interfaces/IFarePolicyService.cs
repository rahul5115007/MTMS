
using MTMS.Domain.Entities;

namespace MTMS.Application.Interfaces;

public interface IFarePolicyService
{
    Task<List<FarePolicy>> GetAllPoliciesAsync(
        CancellationToken cancellationToken = default);

    Task<FarePolicy?> GetPolicyByIdAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task AddPolicyAsync(
        FarePolicy policy,
        CancellationToken cancellationToken = default);

    Task UpdatePolicyAsync(
        FarePolicy policy,
        CancellationToken cancellationToken = default);

    Task DeactivatePolicyAsync(
        int id,
        CancellationToken cancellationToken = default);
}
