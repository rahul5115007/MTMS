
using Microsoft.EntityFrameworkCore;
using MTMS.Application.Interfaces;
using MTMS.Domain.Entities;
using MTMS.Infrastructure.Data;

namespace MTMS.Infrastructure.Services;

public class FarePolicyService : IFarePolicyService
{
    private const int MaximumResults = 100;

    private readonly MTMSDbContext _context;

    public FarePolicyService(MTMSDbContext context)
    {
        _context = context;
    }

    public async Task<List<FarePolicy>> GetAllPoliciesAsync(
        CancellationToken cancellationToken = default)
    {
        return await _context.FarePolicies
            .Include(p => p.FareSlabs)
            .AsNoTracking()
            .OrderBy(p => p.PolicyName)
            .ThenBy(p => p.Id)
            .Take(MaximumResults)
            .ToListAsync(cancellationToken);
    }

    public async Task<FarePolicy?> GetPolicyByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        if (id <= 0)
        {
            return null;
        }

        return await _context.FarePolicies
            .Include(p => p.FareSlabs)
            .AsNoTracking()
            .FirstOrDefaultAsync(
                p => p.Id == id,
                cancellationToken);
    }

    public async Task AddPolicyAsync(
        FarePolicy policy,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(policy);

        NormalizeAndValidatePolicy(policy);

        await ValidatePolicyOverlapAsync(
            policy,
            cancellationToken: cancellationToken);

        _context.FarePolicies.Add(policy);

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdatePolicyAsync(
        FarePolicy policy,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(policy);

        if (policy.Id <= 0)
        {
            throw new ArgumentException(
                "A valid fare policy ID is required.",
                nameof(policy));
        }

        NormalizeAndValidatePolicy(policy);

        var existingPolicy = await _context.FarePolicies
            .FirstOrDefaultAsync(
                p => p.Id == policy.Id,
                cancellationToken);

        if (existingPolicy == null)
        {
            throw new KeyNotFoundException(
                "Fare policy not found.");
        }

        await ValidatePolicyOverlapAsync(
            policy,
            policy.Id,
            cancellationToken);

        existingPolicy.PolicyName = policy.PolicyName;
        existingPolicy.FareProduct = policy.FareProduct;
        existingPolicy.EffectiveFrom = policy.EffectiveFrom;
        existingPolicy.EffectiveTo = policy.EffectiveTo;
        existingPolicy.IsActive = policy.IsActive;

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeactivatePolicyAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        if (id <= 0)
        {
            throw new ArgumentException(
                "A valid fare policy ID is required.",
                nameof(id));
        }

        var policy = await _context.FarePolicies
            .FirstOrDefaultAsync(
                p => p.Id == id,
                cancellationToken);

        if (policy == null)
        {
            throw new KeyNotFoundException(
                "Fare policy not found.");
        }

        policy.IsActive = false;

        await _context.SaveChangesAsync(cancellationToken);
    }

    private static void NormalizeAndValidatePolicy(
        FarePolicy policy)
    {
        policy.PolicyName = policy.PolicyName?.Trim()
            ?? string.Empty;

        policy.FareProduct = policy.FareProduct?.Trim()
            ?? string.Empty;

        if (string.IsNullOrWhiteSpace(policy.PolicyName))
        {
            throw new ArgumentException(
                "Policy name is required.");
        }

        if (policy.PolicyName.Length > 100)
        {
            throw new ArgumentException(
                "Policy name cannot exceed 100 characters.");
        }

        if (string.IsNullOrWhiteSpace(policy.FareProduct))
        {
            throw new ArgumentException(
                "Fare product is required.");
        }

        if (policy.FareProduct.Length > 30)
        {
            throw new ArgumentException(
                "Fare product cannot exceed 30 characters.");
        }

        if (policy.EffectiveFrom == DateTime.MinValue)
        {
            throw new ArgumentException(
                "A valid Effective From date is required.");
        }

        policy.EffectiveFrom = policy.EffectiveFrom.Date;
        policy.EffectiveTo = policy.EffectiveTo?.Date;

        if (policy.EffectiveTo.HasValue &&
            policy.EffectiveTo.Value < policy.EffectiveFrom)
        {
            throw new ArgumentException(
                "Effective To cannot be earlier than Effective From.");
        }
    }

    private async Task ValidatePolicyOverlapAsync(
        FarePolicy policy,
        int? excludePolicyId = null,
        CancellationToken cancellationToken = default)
    {
        // Inactive policies do not participate in overlap validation.
        if (!policy.IsActive)
        {
            return;
        }

        var startDate = policy.EffectiveFrom;
        var endDate = policy.EffectiveTo;

        var overlappingPolicyExists =
            await _context.FarePolicies.AnyAsync(
                existing =>
                    existing.IsActive &&
                    existing.FareProduct == policy.FareProduct &&

                    (!excludePolicyId.HasValue ||
                     existing.Id != excludePolicyId.Value) &&

                    (endDate == null ||
                     existing.EffectiveFrom <= endDate.Value) &&

                    (existing.EffectiveTo == null ||
                     existing.EffectiveTo >= startDate),

                cancellationToken);

        if (overlappingPolicyExists)
        {
            throw new InvalidOperationException(
                "Another active fare policy for this fare product " +
                "already exists during the selected effective date range.");
        }
    }
}
