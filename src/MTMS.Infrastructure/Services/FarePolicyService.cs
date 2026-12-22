
using Microsoft.EntityFrameworkCore;
using MTMS.Application.Interfaces;
using MTMS.Domain.Entities;
using MTMS.Infrastructure.Data;

namespace MTMS.Infrastructure.Services;

public class FarePolicyService : IFarePolicyService
{
    private readonly MTMSDbContext _context;

    public FarePolicyService(MTMSDbContext context)
    {
        _context = context;
    }

    public async Task<List<FarePolicy>> GetAllPoliciesAsync()
    {
        return await _context.FarePolicies
            .Include(p => p.FareSlabs)
            .AsNoTracking()
            .OrderBy(p => p.PolicyName)
            .ToListAsync();
    }

    public async Task<FarePolicy?> GetPolicyByIdAsync(int id)
    {
        return await _context.FarePolicies
            .Include(p => p.FareSlabs)
            .FirstOrDefaultAsync(p => p.Id == id);
    }

    public async Task AddPolicyAsync(FarePolicy policy)
    {
        ValidatePolicy(policy);

        policy.PolicyName = policy.PolicyName.Trim();
        policy.FareProduct = policy.FareProduct.Trim();

        policy.EffectiveFrom = policy.EffectiveFrom.Date;
        policy.EffectiveTo = policy.EffectiveTo?.Date;

        await ValidatePolicyOverlapAsync(policy);

        _context.FarePolicies.Add(policy);

        await _context.SaveChangesAsync();
    }

    public async Task UpdatePolicyAsync(FarePolicy policy)
    {
        ValidatePolicy(policy);

        var existingPolicy = await _context.FarePolicies
            .FirstOrDefaultAsync(p => p.Id == policy.Id);

        if (existingPolicy == null)
        {
            throw new KeyNotFoundException(
                "Fare policy not found.");
        }

        policy.PolicyName = policy.PolicyName.Trim();
        policy.FareProduct = policy.FareProduct.Trim();

        policy.EffectiveFrom = policy.EffectiveFrom.Date;
        policy.EffectiveTo = policy.EffectiveTo?.Date;

        await ValidatePolicyOverlapAsync(policy, policy.Id);

        existingPolicy.PolicyName = policy.PolicyName;
        existingPolicy.FareProduct = policy.FareProduct;
        existingPolicy.EffectiveFrom = policy.EffectiveFrom;
        existingPolicy.EffectiveTo = policy.EffectiveTo;
        existingPolicy.IsActive = policy.IsActive;

        await _context.SaveChangesAsync();
    }

    public async Task DeactivatePolicyAsync(int id)
    {
        var policy = await _context.FarePolicies
            .FirstOrDefaultAsync(p => p.Id == id);

        if (policy == null)
        {
            throw new KeyNotFoundException(
                "Fare policy not found.");
        }

        policy.IsActive = false;

        await _context.SaveChangesAsync();
    }

    private static void ValidatePolicy(FarePolicy policy)
    {
        if (policy == null)
        {
            throw new ArgumentNullException(nameof(policy));
        }

        if (string.IsNullOrWhiteSpace(policy.PolicyName))
        {
            throw new InvalidOperationException(
                "Policy name is required.");
        }

        if (string.IsNullOrWhiteSpace(policy.FareProduct))
        {
            throw new InvalidOperationException(
                "Fare product is required.");
        }

        if (policy.EffectiveTo.HasValue &&
            policy.EffectiveTo.Value.Date <
            policy.EffectiveFrom.Date)
        {
            throw new InvalidOperationException(
                "Effective To cannot be earlier than Effective From.");
        }
    }

    private async Task ValidatePolicyOverlapAsync(
        FarePolicy policy,
        int? excludePolicyId = null)
    {
        // Inactive policies do not participate in overlap validation.
        if (!policy.IsActive)
        {
            return;
        }

        var startDate = policy.EffectiveFrom.Date;
        var endDate = policy.EffectiveTo?.Date;

        var overlappingPolicyExists = await _context.FarePolicies
            .AnyAsync(existing =>
                existing.IsActive &&
                existing.FareProduct == policy.FareProduct &&
                (!excludePolicyId.HasValue ||
                 existing.Id != excludePolicyId.Value) &&

                // Existing policy starts before the new policy ends,
                // or has no end date.
                (endDate == null ||
                 existing.EffectiveFrom <= endDate.Value) &&

                // Existing policy ends after the new policy starts,
                // or has no end date.
                (existing.EffectiveTo == null ||
                 existing.EffectiveTo >= startDate));

        if (overlappingPolicyExists)
        {
            throw new InvalidOperationException(
                "Another active fare policy for this fare product " +
                "already exists during the selected effective date range.");
        }
    }
}
