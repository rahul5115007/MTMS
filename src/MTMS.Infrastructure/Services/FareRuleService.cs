
using Microsoft.EntityFrameworkCore;
using MTMS.Application.Interfaces;
using MTMS.Domain.Entities;
using MTMS.Infrastructure.Data;

namespace MTMS.Infrastructure.Services;

public class FareRuleService : IFareRuleService
{
    private const int MaximumResults = 100;
    private const decimal MaximumRuleValue = 100000m;

    private readonly MTMSDbContext _context;

    public FareRuleService(MTMSDbContext context)
    {
        _context = context;
    }

    public async Task<List<FareRule>> GetRulesByPolicyAsync(
        int farePolicyId,
        CancellationToken cancellationToken = default)
    {
        if (farePolicyId <= 0)
        {
            return new List<FareRule>();
        }

        return await _context.FareRules
            .AsNoTracking()
            .Where(r => r.FarePolicyId == farePolicyId)
            .OrderBy(r => r.RuleName)
            .ThenBy(r => r.Id)
            .Take(MaximumResults)
            .ToListAsync(cancellationToken);
    }

    public async Task<FareRule?> GetRuleByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        if (id <= 0)
        {
            return null;
        }

        return await _context.FareRules
            .AsNoTracking()
            .FirstOrDefaultAsync(
                r => r.Id == id,
                cancellationToken);
    }

    public async Task AddRuleAsync(
        FareRule rule,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(rule);

        await ValidateRuleAsync(
            rule,
            excludedRuleId: null,
            cancellationToken);

        _context.FareRules.Add(rule);

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateRuleAsync(
        FareRule rule,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(rule);

        if (rule.Id <= 0)
        {
            throw new ArgumentException(
                "A valid fare rule ID is required.",
                nameof(rule));
        }

        var existingRule = await _context.FareRules
            .FirstOrDefaultAsync(
                r => r.Id == rule.Id,
                cancellationToken);

        if (existingRule == null)
        {
            throw new KeyNotFoundException("Fare rule not found.");
        }

        // Preserve the original policy association.
        rule.FarePolicyId = existingRule.FarePolicyId;

        await ValidateRuleAsync(
            rule,
            rule.Id,
            cancellationToken);

        existingRule.RuleCode = rule.RuleCode;
        existingRule.RuleName = rule.RuleName;
        existingRule.Description = rule.Description;
        existingRule.RuleValue = rule.RuleValue;
        existingRule.RuleUnit = rule.RuleUnit;
        existingRule.IsActive = rule.IsActive;

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteRuleAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        if (id <= 0)
        {
            throw new ArgumentException(
                "A valid fare rule ID is required.",
                nameof(id));
        }

        var rule = await _context.FareRules
            .FirstOrDefaultAsync(
                r => r.Id == id,
                cancellationToken);

        if (rule == null)
        {
            throw new KeyNotFoundException("Fare rule not found.");
        }

        _context.FareRules.Remove(rule);

        await _context.SaveChangesAsync(cancellationToken);
    }

    private async Task ValidateRuleAsync(
        FareRule rule,
        int? excludedRuleId,
        CancellationToken cancellationToken)
    {
        rule.RuleCode = rule.RuleCode?.Trim() ?? string.Empty;
        rule.RuleName = rule.RuleName?.Trim() ?? string.Empty;
        rule.Description = rule.Description?.Trim();
        rule.RuleUnit = rule.RuleUnit?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(rule.RuleCode))
        {
            throw new ArgumentException("Rule code is required.");
        }

        if (rule.RuleCode.Length > 50)
        {
            throw new ArgumentException(
                "Rule code cannot exceed 50 characters.");
        }

        if (string.IsNullOrWhiteSpace(rule.RuleName))
        {
            throw new ArgumentException("Rule name is required.");
        }

        if (rule.RuleName.Length > 100)
        {
            throw new ArgumentException(
                "Rule name cannot exceed 100 characters.");
        }

        if (rule.Description?.Length > 500)
        {
            throw new ArgumentException(
                "Description cannot exceed 500 characters.");
        }

        if (string.IsNullOrWhiteSpace(rule.RuleUnit))
        {
            throw new ArgumentException("Rule unit is required.");
        }

        if (rule.RuleUnit.Length > 20)
        {
            throw new ArgumentException(
                "Rule unit cannot exceed 20 characters.");
        }

        if (rule.RuleValue < 0 ||
            rule.RuleValue > MaximumRuleValue)
        {
            throw new ArgumentException(
                "Rule value must be between 0 and 100000.");
        }

        if (rule.FarePolicyId <= 0)
        {
            throw new ArgumentException(
                "A valid fare policy ID is required.");
        }

        bool policyExists = await _context.FarePolicies
            .AnyAsync(
                p => p.Id == rule.FarePolicyId,
                cancellationToken);

        if (!policyExists)
        {
            throw new KeyNotFoundException(
                "Selected fare policy does not exist.");
        }

        bool duplicateCode = await _context.FareRules
            .AnyAsync(
                r => r.FarePolicyId == rule.FarePolicyId &&
                     r.RuleCode == rule.RuleCode &&
                     r.Id != excludedRuleId,
                cancellationToken);

        if (duplicateCode)
        {
            throw new InvalidOperationException(
                "This rule code already exists in the selected policy.");
        }
    }
}
