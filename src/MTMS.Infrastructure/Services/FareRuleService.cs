
using Microsoft.EntityFrameworkCore;
using MTMS.Application.Interfaces;
using MTMS.Domain.Entities;
using MTMS.Infrastructure.Data;

namespace MTMS.Infrastructure.Services;

public class FareRuleService : IFareRuleService
{
    private readonly MTMSDbContext _context;

    public FareRuleService(MTMSDbContext context)
    {
        _context = context;
    }

    public async Task<List<FareRule>> GetRulesByPolicyAsync(
        int farePolicyId)
    {
        return await _context.FareRules
            .Where(r => r.FarePolicyId == farePolicyId)
            .AsNoTracking()
            .OrderBy(r => r.RuleName)
            .ToListAsync();
    }

    public async Task<FareRule?> GetRuleByIdAsync(int id)
    {
        return await _context.FareRules
            .FirstOrDefaultAsync(r => r.Id == id);
    }

    public async Task AddRuleAsync(FareRule rule)
    {
        await ValidateRuleAsync(rule);

        _context.FareRules.Add(rule);

        await _context.SaveChangesAsync();
    }

    public async Task UpdateRuleAsync(FareRule rule)
    {
        if (rule == null)
        {
            throw new ArgumentNullException(nameof(rule));
        }

        var existingRule = await _context.FareRules
            .FirstOrDefaultAsync(r => r.Id == rule.Id);

        if (existingRule == null)
        {
            throw new KeyNotFoundException("Fare rule not found.");
        }

        await ValidateRuleAsync(rule, rule.Id);

        existingRule.RuleCode = rule.RuleCode;
        existingRule.RuleName = rule.RuleName;
        existingRule.Description = rule.Description;
        existingRule.RuleValue = rule.RuleValue;
        existingRule.RuleUnit = rule.RuleUnit;
        existingRule.IsActive = rule.IsActive;

        await _context.SaveChangesAsync();
    }

    public async Task DeleteRuleAsync(int id)
    {
        var rule = await _context.FareRules
            .FirstOrDefaultAsync(r => r.Id == id);

        if (rule == null)
        {
            throw new KeyNotFoundException("Fare rule not found.");
        }

        _context.FareRules.Remove(rule);

        await _context.SaveChangesAsync();
    }

    private async Task ValidateRuleAsync(
        FareRule rule,
        int? excludedRuleId = null)
    {
        if (rule == null)
        {
            throw new ArgumentNullException(nameof(rule));
        }

        // Normalize input values.
        rule.RuleCode = rule.RuleCode?.Trim() ?? string.Empty;
        rule.RuleName = rule.RuleName?.Trim() ?? string.Empty;
        rule.Description = rule.Description?.Trim();
        rule.RuleUnit = rule.RuleUnit?.Trim() ?? string.Empty;

        // Required field validation.
        if (string.IsNullOrWhiteSpace(rule.RuleCode) ||
            string.IsNullOrWhiteSpace(rule.RuleName) ||
            string.IsNullOrWhiteSpace(rule.RuleUnit))
        {
            throw new InvalidOperationException(
                "Rule code, name and unit are required.");
        }

        // Rule value validation.
        if (rule.RuleValue < 0 || rule.RuleValue > 100000)
        {
            throw new InvalidOperationException(
                "Rule value must be between 0 and 100000.");
        }

        // Fare policy validation.
        bool policyExists = await _context.FarePolicies
            .AnyAsync(p => p.Id == rule.FarePolicyId);

        if (!policyExists)
        {
            throw new InvalidOperationException(
                "Selected fare policy does not exist.");
        }

        // Duplicate rule code validation within the same policy.
        bool duplicateCode = await _context.FareRules
            .AnyAsync(r =>
                r.FarePolicyId == rule.FarePolicyId &&
                r.RuleCode == rule.RuleCode &&
                r.Id != excludedRuleId);

        if (duplicateCode)
        {
            throw new InvalidOperationException(
                "This rule code already exists in the selected policy.");
        }
    }
}
