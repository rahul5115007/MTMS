
using Microsoft.EntityFrameworkCore;
using MTMS.Domain.Entities;
using MTMS.Infrastructure.Services;
using MTMS.IntegrationTests.Fixtures;

namespace MTMS.IntegrationTests;

public class FareRuleIntegrationTests : IClassFixture<SqlServerFixture>
{
    private readonly SqlServerFixture _fixture;

    public FareRuleIntegrationTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
    }

    // 1. Get all rules belonging to a policy
    [Fact]
    public async Task GetRulesByPolicyAsync_ReturnsPolicyRules()
    {
        var policy = CreatePolicy();
        var rule = CreateRule(policy);

        try
        {
            await SavePolicyWithRulesAsync(policy, rule);

            var service = new FareRuleService(_fixture.Context);

            var results = await service.GetRulesByPolicyAsync(policy.Id);

            Assert.Contains(results, r => r.Id == rule.Id);
        }
        finally
        {
            await CleanupAsync(policy.Id);
        }
    }

    // 2. Get rule by ID
    [Fact]
    public async Task GetRuleByIdAsync_ReturnsCorrectRule()
    {
        var policy = CreatePolicy();
        var rule = CreateRule(policy);

        try
        {
            await SavePolicyWithRulesAsync(policy, rule);

            var service = new FareRuleService(_fixture.Context);

            var result = await service.GetRuleByIdAsync(rule.Id);

            Assert.NotNull(result);
            Assert.Equal(rule.Id, result.Id);
            Assert.Equal(rule.RuleCode, result.RuleCode);
            Assert.Equal(policy.Id, result.FarePolicyId);
        }
        finally
        {
            await CleanupAsync(policy.Id);
        }
    }

    // 3. Add a new rule
    [Fact]
    public async Task AddRuleAsync_SavesRuleToSqlServer()
    {
        var policy = CreatePolicy();

        try
        {
            _fixture.Context.FarePolicies.Add(policy);
            await _fixture.Context.SaveChangesAsync();

            var rule = CreateRule(policy);
            rule.RuleCode = $" {rule.RuleCode} ";
            rule.RuleName = " Integration Test Rule ";
            rule.RuleUnit = " Minutes ";
            rule.Description = " Integration test description ";

            var service = new FareRuleService(_fixture.Context);

            await service.AddRuleAsync(rule);

            var savedRule = await _fixture.Context.FareRules
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.Id == rule.Id);

            Assert.NotNull(savedRule);
            Assert.Equal(rule.RuleCode.Trim(), savedRule.RuleCode);
            Assert.Equal("Integration Test Rule", savedRule.RuleName);
            Assert.Equal("Minutes", savedRule.RuleUnit);
            Assert.Equal("Integration test description", savedRule.Description);
        }
        finally
        {
            await CleanupAsync(policy.Id);
        }
    }

    // 4. Update an existing rule
    [Fact]
    public async Task UpdateRuleAsync_UpdatesRuleInSqlServer()
    {
        var policy = CreatePolicy();
        var rule = CreateRule(policy);

        try
        {
            await SavePolicyWithRulesAsync(policy, rule);

            var updatedRule = new FareRule
            {
                Id = rule.Id,
                FarePolicyId = policy.Id,
                RuleCode = " UPDATED_CODE ",
                RuleName = " Updated Integration Rule ",
                Description = " Updated description ",
                RuleValue = 25,
                RuleUnit = " Minutes ",
                IsActive = false
            };

            var service = new FareRuleService(_fixture.Context);

            await service.UpdateRuleAsync(updatedRule);

            var savedRule = await _fixture.Context.FareRules
                .AsNoTracking()
                .FirstAsync(r => r.Id == rule.Id);

            Assert.Equal("UPDATED_CODE", savedRule.RuleCode);
            Assert.Equal("Updated Integration Rule", savedRule.RuleName);
            Assert.Equal("Updated description", savedRule.Description);
            Assert.Equal(25m, savedRule.RuleValue);
            Assert.Equal("Minutes", savedRule.RuleUnit);
            Assert.False(savedRule.IsActive);
        }
        finally
        {
            await CleanupAsync(policy.Id);
        }
    }

    // 5. Delete a rule
    [Fact]
    public async Task DeleteRuleAsync_RemovesRuleFromSqlServer()
    {
        var policy = CreatePolicy();
        var rule = CreateRule(policy);

        try
        {
            await SavePolicyWithRulesAsync(policy, rule);

            var service = new FareRuleService(_fixture.Context);

            await service.DeleteRuleAsync(rule.Id);

            var deletedRule = await _fixture.Context.FareRules
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.Id == rule.Id);

            Assert.Null(deletedRule);
        }
        finally
        {
            await CleanupAsync(policy.Id);
        }
    }

    // 6. Reject empty rule code
    [Fact]
    public async Task AddRuleAsync_EmptyRuleCode_ThrowsException()
    {
        var policy = CreatePolicy();

        try
        {
            await SavePolicyWithRulesAsync(policy);

            var rule = CreateRule(policy);
            rule.RuleCode = " ";

            var service = new FareRuleService(_fixture.Context);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.AddRuleAsync(rule));
        }
        finally
        {
            await CleanupAsync(policy.Id);
        }
    }

    // 7. Reject empty rule name
    [Fact]
    public async Task AddRuleAsync_EmptyRuleName_ThrowsException()
    {
        var policy = CreatePolicy();

        try
        {
            await SavePolicyWithRulesAsync(policy);

            var rule = CreateRule(policy);
            rule.RuleName = " ";

            var service = new FareRuleService(_fixture.Context);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.AddRuleAsync(rule));
        }
        finally
        {
            await CleanupAsync(policy.Id);
        }
    }

    // 8. Reject empty rule unit
    [Fact]
    public async Task AddRuleAsync_EmptyRuleUnit_ThrowsException()
    {
        var policy = CreatePolicy();

        try
        {
            await SavePolicyWithRulesAsync(policy);

            var rule = CreateRule(policy);
            rule.RuleUnit = " ";

            var service = new FareRuleService(_fixture.Context);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.AddRuleAsync(rule));
        }
        finally
        {
            await CleanupAsync(policy.Id);
        }
    }

    // 9. Reject negative rule value
    [Fact]
    public async Task AddRuleAsync_NegativeRuleValue_ThrowsException()
    {
        var policy = CreatePolicy();

        try
        {
            await SavePolicyWithRulesAsync(policy);

            var rule = CreateRule(policy);
            rule.RuleValue = -1;

            var service = new FareRuleService(_fixture.Context);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.AddRuleAsync(rule));
        }
        finally
        {
            await CleanupAsync(policy.Id);
        }
    }

    // 10. Reject rule value greater than 100000
    [Fact]
    public async Task AddRuleAsync_ExcessiveRuleValue_ThrowsException()
    {
        var policy = CreatePolicy();

        try
        {
            await SavePolicyWithRulesAsync(policy);

            var rule = CreateRule(policy);
            rule.RuleValue = 100001;

            var service = new FareRuleService(_fixture.Context);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.AddRuleAsync(rule));
        }
        finally
        {
            await CleanupAsync(policy.Id);
        }
    }

    // 11. Allow zero rule value
    [Fact]
    public async Task AddRuleAsync_ZeroRuleValue_SavesSuccessfully()
    {
        var policy = CreatePolicy();

        try
        {
            await SavePolicyWithRulesAsync(policy);

            var rule = CreateRule(policy);
            rule.RuleValue = 0;

            var service = new FareRuleService(_fixture.Context);

            await service.AddRuleAsync(rule);

            Assert.True(rule.Id > 0);
            Assert.Equal(0m, rule.RuleValue);
        }
        finally
        {
            await CleanupAsync(policy.Id);
        }
    }

    // 12. Allow maximum rule value
    [Fact]
    public async Task AddRuleAsync_MaximumRuleValue_SavesSuccessfully()
    {
        var policy = CreatePolicy();

        try
        {
            await SavePolicyWithRulesAsync(policy);

            var rule = CreateRule(policy);
            rule.RuleValue = 100000;

            var service = new FareRuleService(_fixture.Context);

            await service.AddRuleAsync(rule);

            Assert.True(rule.Id > 0);
            Assert.Equal(100000m, rule.RuleValue);
        }
        finally
        {
            await CleanupAsync(policy.Id);
        }
    }

    // 13. Reject nonexistent fare policy
    [Fact]
    public async Task AddRuleAsync_NonexistentPolicy_ThrowsException()
    {
        var rule = new FareRule
        {
            FarePolicyId = int.MaxValue,
            RuleCode = "TEST_RULE",
            RuleName = "Test Rule",
            RuleValue = 10,
            RuleUnit = "Minutes",
            IsActive = true
        };

        var service = new FareRuleService(_fixture.Context);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.AddRuleAsync(rule));
    }

    // 14. Reject duplicate rule code within the same policy
    [Fact]
    public async Task AddRuleAsync_DuplicateRuleCode_ThrowsException()
    {
        var policy = CreatePolicy();
        var existingRule = CreateRule(policy);

        try
        {
            await SavePolicyWithRulesAsync(policy, existingRule);

            var duplicateRule = CreateRule(policy);
            duplicateRule.RuleCode = existingRule.RuleCode;

            var service = new FareRuleService(_fixture.Context);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.AddRuleAsync(duplicateRule));
        }
        finally
        {
            await CleanupAsync(policy.Id);
        }
    }

    // 15. Allow the same rule code under a different policy
    // 15. Allow the same rule code under a different policy
    [Fact]
    public async Task AddRuleAsync_SameCodeDifferentPolicy_SavesSuccessfully()
    {
        var firstPolicy = CreatePolicy();
        var secondPolicy = CreatePolicy();

        var sharedCode = $"SHARED_{Guid.NewGuid():N}"[..20];

        try
        {
            // Save both policies first.
            await SavePolicyWithRulesAsync(firstPolicy);
            await SavePolicyWithRulesAsync(secondPolicy);

            // Create rules after policy IDs have been generated.
            var firstRule = CreateRule(firstPolicy, sharedCode);
            var secondRule = CreateRule(secondPolicy, sharedCode);

            var service = new FareRuleService(_fixture.Context);

            await service.AddRuleAsync(firstRule);
            await service.AddRuleAsync(secondRule);

            Assert.True(firstRule.Id > 0);
            Assert.True(secondRule.Id > 0);

            Assert.Equal(firstPolicy.Id, firstRule.FarePolicyId);
            Assert.Equal(secondPolicy.Id, secondRule.FarePolicyId);

            Assert.Equal(sharedCode, firstRule.RuleCode);
            Assert.Equal(sharedCode, secondRule.RuleCode);
        }
        finally
        {
            await CleanupAsync(firstPolicy.Id, secondPolicy.Id);
        }
    }

    // 16. Reject update with duplicate code belonging to another rule
    [Fact]
    public async Task UpdateRuleAsync_DuplicateRuleCode_ThrowsException()
    {
        var policy = CreatePolicy();

        var firstRule = CreateRule(policy);
        var secondRule = CreateRule(policy);

        try
        {
            await SavePolicyWithRulesAsync(
                policy,
                firstRule,
                secondRule);

            var updatedRule = new FareRule
            {
                Id = firstRule.Id,
                FarePolicyId = policy.Id,
                RuleCode = secondRule.RuleCode,
                RuleName = "Updated Rule",
                Description = "Updated description",
                RuleValue = 20,
                RuleUnit = "Minutes",
                IsActive = true
            };

            var service = new FareRuleService(_fixture.Context);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.UpdateRuleAsync(updatedRule));
        }
        finally
        {
            await CleanupAsync(policy.Id);
        }
    }

    // 17. Allow updating a rule without treating its own code as duplicate
    [Fact]
    public async Task UpdateRuleAsync_SameRuleCode_UpdatesSuccessfully()
    {
        var policy = CreatePolicy();
        var rule = CreateRule(policy);

        try
        {
            await SavePolicyWithRulesAsync(policy, rule);

            var updatedRule = new FareRule
            {
                Id = rule.Id,
                FarePolicyId = policy.Id,
                RuleCode = rule.RuleCode,
                RuleName = "Updated Without Changing Code",
                Description = "Updated description",
                RuleValue = 50,
                RuleUnit = "Minutes",
                IsActive = true
            };

            var service = new FareRuleService(_fixture.Context);

            await service.UpdateRuleAsync(updatedRule);

            var savedRule = await _fixture.Context.FareRules
                .AsNoTracking()
                .FirstAsync(r => r.Id == rule.Id);

            Assert.Equal(rule.RuleCode, savedRule.RuleCode);
            Assert.Equal("Updated Without Changing Code", savedRule.RuleName);
        }
        finally
        {
            await CleanupAsync(policy.Id);
        }
    }

    // 18. Reject update when rule does not exist
    [Fact]
    public async Task UpdateRuleAsync_MissingRule_ThrowsException()
    {
        var service = new FareRuleService(_fixture.Context);

        var rule = new FareRule
        {
            Id = int.MaxValue,
            FarePolicyId = 1,
            RuleCode = "TEST_RULE",
            RuleName = "Test Rule",
            RuleValue = 10,
            RuleUnit = "Minutes"
        };

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => service.UpdateRuleAsync(rule));
    }

    // 19. Reject deletion when rule does not exist
    [Fact]
    public async Task DeleteRuleAsync_MissingRule_ThrowsException()
    {
        var service = new FareRuleService(_fixture.Context);

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => service.DeleteRuleAsync(int.MaxValue));
    }

    // Helpers

    private static FarePolicy CreatePolicy()
    {
        return new FarePolicy
        {
            PolicyName = $"Integration Policy {Guid.NewGuid():N}",
            FareProduct = $"T{Guid.NewGuid():N}"[..20].ToUpperInvariant(),
            EffectiveFrom = new DateTime(2099, 1, 1),
            EffectiveTo = new DateTime(2099, 12, 31),
            IsActive = true
        };
    }

    private static FareRule CreateRule(
        FarePolicy policy,
        string? ruleCode = null)
    {
        return new FareRule
        {
            FarePolicyId = policy.Id,
            FarePolicy = policy,
            RuleCode = ruleCode ?? $"R{Guid.NewGuid():N}"[..20].ToUpperInvariant(),
            RuleName = $"Integration Rule {Guid.NewGuid():N}",
            Description = "Integration test rule",
            RuleValue = 10,
            RuleUnit = "Minutes",
            IsActive = true
        };
    }

    private async Task SavePolicyWithRulesAsync(
        FarePolicy policy,
        params FareRule[] rules)
    {
        _fixture.Context.FarePolicies.Add(policy);

        await _fixture.Context.SaveChangesAsync();

        foreach (var rule in rules)
        {
            rule.FarePolicyId = policy.Id;
            rule.FarePolicy = policy;
        }

        if (rules.Length > 0)
        {
            _fixture.Context.FareRules.AddRange(rules);
            await _fixture.Context.SaveChangesAsync();
        }
    }

    private async Task CleanupAsync(params int[] policyIds)
    {
        if (policyIds.Length == 0)
        {
            return;
        }

        var rules = await _fixture.Context.FareRules
            .Where(r => policyIds.Contains(r.FarePolicyId))
            .ToListAsync();

        _fixture.Context.FareRules.RemoveRange(rules);
        await _fixture.Context.SaveChangesAsync();

        var policies = await _fixture.Context.FarePolicies
            .Where(p => policyIds.Contains(p.Id))
            .ToListAsync();

        _fixture.Context.FarePolicies.RemoveRange(policies);
        await _fixture.Context.SaveChangesAsync();
    }
}
