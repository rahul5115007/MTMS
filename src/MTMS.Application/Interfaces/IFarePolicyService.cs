using MTMS.Domain.Entities;

namespace MTMS.Application.Interfaces;

public interface IFarePolicyService
{
    Task<List<FarePolicy>> GetAllPoliciesAsync();

    Task<FarePolicy?> GetPolicyByIdAsync(int id);

    Task AddPolicyAsync(FarePolicy policy);

    Task UpdatePolicyAsync(FarePolicy policy);

    Task DeactivatePolicyAsync(int id);
}