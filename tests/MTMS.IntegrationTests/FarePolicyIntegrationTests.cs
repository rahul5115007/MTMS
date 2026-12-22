
using Microsoft.EntityFrameworkCore;
using MTMS.Domain.Entities;
using MTMS.Infrastructure.Services;
using MTMS.IntegrationTests.Fixtures;

namespace MTMS.IntegrationTests;

public class FarePolicyIntegrationTests : IClassFixture<SqlServerFixture>
{
    private readonly SqlServerFixture _fixture;

    public FarePolicyIntegrationTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
    }

    // 1. Get all fare policies
    [Fact]
    public async Task GetAllPoliciesAsync_ReturnsFarePolicies()
    {
        var policy = CreatePolicy();

        try
        {
            _fixture.Context.FarePolicies.Add(policy);
            await _fixture.Context.SaveChangesAsync();

            var service = new FarePolicyService(_fixture.Context);

            var results = await service.GetAllPoliciesAsync();

            Assert.Contains(results, p => p.Id == policy.Id);
        }
        finally
        {
            await CleanupAsync(policy.Id);
        }
    }

    // 2. Get policy by ID
    [Fact]
    public async Task GetPolicyByIdAsync_ReturnsCorrectPolicy()
    {
        var policy = CreatePolicy();

        try
        {
            _fixture.Context.FarePolicies.Add(policy);
            await _fixture.Context.SaveChangesAsync();

            var service = new FarePolicyService(_fixture.Context);

            var result = await service.GetPolicyByIdAsync(policy.Id);

            Assert.NotNull(result);
            Assert.Equal(policy.Id, result.Id);
            Assert.Equal(policy.PolicyName, result.PolicyName);
        }
        finally
        {
            await CleanupAsync(policy.Id);
        }
    }

    // 3. Add policy successfully and verify trimming/date normalization
    [Fact]
    public async Task AddPolicyAsync_SavesPolicyToSqlServer()
    {
        var product = CreateUniqueProduct();

        var policy = new FarePolicy
        {
            PolicyName = " Integration Test Policy ",
            FareProduct = $" {product} ",
            EffectiveFrom = new DateTime(2090, 1, 1, 10, 30, 0),
            EffectiveTo = new DateTime(2090, 12, 31, 18, 45, 0),
            IsActive = true
        };

        try
        {
            var service = new FarePolicyService(_fixture.Context);

            await service.AddPolicyAsync(policy);

            var savedPolicy = await _fixture.Context.FarePolicies
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == policy.Id);

            Assert.NotNull(savedPolicy);
            Assert.Equal("Integration Test Policy", savedPolicy.PolicyName);
            Assert.Equal(product, savedPolicy.FareProduct);
            Assert.Equal(new DateTime(2090, 1, 1), savedPolicy.EffectiveFrom);
            Assert.Equal(new DateTime(2090, 12, 31), savedPolicy.EffectiveTo);
        }
        finally
        {
            await CleanupAsync(policy.Id);
        }
    }

    // 4. Update existing policy
    [Fact]
    public async Task UpdatePolicyAsync_UpdatesPolicyInSqlServer()
    {
        var policy = CreatePolicy();

        try
        {
            _fixture.Context.FarePolicies.Add(policy);
            await _fixture.Context.SaveChangesAsync();

            var updatedPolicy = new FarePolicy
            {
                Id = policy.Id,
                PolicyName = " Updated Integration Policy ",
                FareProduct = $" {CreateUniqueProduct()} ",
                EffectiveFrom = new DateTime(2091, 1, 1, 12, 0, 0),
                EffectiveTo = new DateTime(2091, 12, 31, 12, 0, 0),
                IsActive = true
            };

            var service = new FarePolicyService(_fixture.Context);

            await service.UpdatePolicyAsync(updatedPolicy);

            var savedPolicy = await _fixture.Context.FarePolicies
                .AsNoTracking()
                .FirstAsync(p => p.Id == policy.Id);

            Assert.Equal("Updated Integration Policy", savedPolicy.PolicyName);
            Assert.Equal(updatedPolicy.FareProduct.Trim(), savedPolicy.FareProduct);
            Assert.Equal(new DateTime(2091, 1, 1), savedPolicy.EffectiveFrom);
            Assert.Equal(new DateTime(2091, 12, 31), savedPolicy.EffectiveTo);
        }
        finally
        {
            await CleanupAsync(policy.Id);
        }
    }

    // 5. Deactivate policy
    [Fact]
    public async Task DeactivatePolicyAsync_SetsPolicyInactive()
    {
        var policy = CreatePolicy();

        try
        {
            _fixture.Context.FarePolicies.Add(policy);
            await _fixture.Context.SaveChangesAsync();

            var service = new FarePolicyService(_fixture.Context);

            await service.DeactivatePolicyAsync(policy.Id);

            var savedPolicy = await _fixture.Context.FarePolicies
                .AsNoTracking()
                .FirstAsync(p => p.Id == policy.Id);

            Assert.False(savedPolicy.IsActive);
        }
        finally
        {
            await CleanupAsync(policy.Id);
        }
    }

    // 6. Reject null policy
    [Fact]
    public async Task AddPolicyAsync_NullPolicy_ThrowsException()
    {
        var service = new FarePolicyService(_fixture.Context);

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => service.AddPolicyAsync(null!));
    }

    // 7. Reject blank policy name
    [Fact]
    public async Task AddPolicyAsync_EmptyPolicyName_ThrowsException()
    {
        var policy = CreatePolicy();
        policy.PolicyName = " ";

        var service = new FarePolicyService(_fixture.Context);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.AddPolicyAsync(policy));
    }

    // 8. Reject blank fare product
    [Fact]
    public async Task AddPolicyAsync_EmptyFareProduct_ThrowsException()
    {
        var policy = CreatePolicy();
        policy.FareProduct = " ";

        var service = new FarePolicyService(_fixture.Context);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.AddPolicyAsync(policy));
    }

    // 9. Reject invalid effective date range
    [Fact]
    public async Task AddPolicyAsync_InvalidDateRange_ThrowsException()
    {
        var policy = CreatePolicy();
        policy.EffectiveFrom = new DateTime(2092, 12, 31);
        policy.EffectiveTo = new DateTime(2092, 1, 1);

        var service = new FarePolicyService(_fixture.Context);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.AddPolicyAsync(policy));
    }

    // 10. Reject overlapping active policies
    [Fact]
    public async Task AddPolicyAsync_OverlappingActivePolicy_ThrowsException()
    {
        var product = CreateUniqueProduct();

        var existingPolicy = CreatePolicy(product);
        existingPolicy.EffectiveFrom = new DateTime(2093, 1, 1);
        existingPolicy.EffectiveTo = new DateTime(2093, 12, 31);

        var newPolicy = CreatePolicy(product);
        newPolicy.EffectiveFrom = new DateTime(2093, 6, 1);
        newPolicy.EffectiveTo = new DateTime(2094, 3, 31);

        try
        {
            _fixture.Context.FarePolicies.Add(existingPolicy);
            await _fixture.Context.SaveChangesAsync();

            var service = new FarePolicyService(_fixture.Context);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.AddPolicyAsync(newPolicy));
        }
        finally
        {
            await CleanupAsync(existingPolicy.Id, newPolicy.Id);
        }
    }

    // 11. Allow overlapping policies for different fare products
    [Fact]
    public async Task AddPolicyAsync_DifferentFareProducts_AllowsSameDateRange()
    {
        var firstPolicy = CreatePolicy();
        var secondPolicy = CreatePolicy();

        firstPolicy.EffectiveFrom = new DateTime(2094, 1, 1);
        firstPolicy.EffectiveTo = new DateTime(2094, 12, 31);

        secondPolicy.EffectiveFrom = new DateTime(2094, 1, 1);
        secondPolicy.EffectiveTo = new DateTime(2094, 12, 31);

        try
        {
            _fixture.Context.FarePolicies.Add(firstPolicy);
            await _fixture.Context.SaveChangesAsync();

            var service = new FarePolicyService(_fixture.Context);

            await service.AddPolicyAsync(secondPolicy);

            Assert.True(secondPolicy.Id > 0);
        }
        finally
        {
            await CleanupAsync(firstPolicy.Id, secondPolicy.Id);
        }
    }

    // 12. Allow overlapping inactive policy
    [Fact]
    public async Task AddPolicyAsync_InactivePolicy_AllowsOverlap()
    {
        var product = CreateUniqueProduct();

        var existingPolicy = CreatePolicy(product);
        var inactivePolicy = CreatePolicy(product);

        existingPolicy.EffectiveFrom = new DateTime(2095, 1, 1);
        existingPolicy.EffectiveTo = new DateTime(2095, 12, 31);

        inactivePolicy.EffectiveFrom = new DateTime(2095, 6, 1);
        inactivePolicy.EffectiveTo = new DateTime(2096, 3, 31);
        inactivePolicy.IsActive = false;

        try
        {
            _fixture.Context.FarePolicies.Add(existingPolicy);
            await _fixture.Context.SaveChangesAsync();

            var service = new FarePolicyService(_fixture.Context);

            await service.AddPolicyAsync(inactivePolicy);

            Assert.True(inactivePolicy.Id > 0);
        }
        finally
        {
            await CleanupAsync(existingPolicy.Id, inactivePolicy.Id);
        }
    }

    // 13. Reject update when another active policy overlaps
    [Fact]
    public async Task UpdatePolicyAsync_OverlappingActivePolicy_ThrowsException()
    {
        var product = CreateUniqueProduct();

        var firstPolicy = CreatePolicy(product);
        var secondPolicy = CreatePolicy(product);

        firstPolicy.EffectiveFrom = new DateTime(2097, 1, 1);
        firstPolicy.EffectiveTo = new DateTime(2097, 6, 30);

        secondPolicy.EffectiveFrom = new DateTime(2097, 7, 1);
        secondPolicy.EffectiveTo = new DateTime(2097, 12, 31);

        try
        {
            _fixture.Context.FarePolicies.AddRange(
                firstPolicy,
                secondPolicy);

            await _fixture.Context.SaveChangesAsync();

            var update = new FarePolicy
            {
                Id = firstPolicy.Id,
                PolicyName = "Updated Overlap Policy",
                FareProduct = product,
                EffectiveFrom = new DateTime(2097, 6, 1),
                EffectiveTo = new DateTime(2097, 8, 1),
                IsActive = true
            };

            var service = new FarePolicyService(_fixture.Context);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.UpdatePolicyAsync(update));
        }
        finally
        {
            await CleanupAsync(firstPolicy.Id, secondPolicy.Id);
        }
    }

    // 14. Reject update when policy does not exist
    [Fact]
    public async Task UpdatePolicyAsync_MissingPolicy_ThrowsException()
    {
        var policy = CreatePolicy();
        policy.Id = int.MaxValue;

        var service = new FarePolicyService(_fixture.Context);

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => service.UpdatePolicyAsync(policy));
    }

    // 15. Reject deactivation when policy does not exist
    [Fact]
    public async Task DeactivatePolicyAsync_MissingPolicy_ThrowsException()
    {
        var service = new FarePolicyService(_fixture.Context);

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => service.DeactivatePolicyAsync(int.MaxValue));
    }

    // 16. Reject update with invalid date range
    [Fact]
    public async Task UpdatePolicyAsync_InvalidDateRange_ThrowsException()
    {
        var policy = CreatePolicy();
        policy.EffectiveFrom = new DateTime(2098, 12, 31);
        policy.EffectiveTo = new DateTime(2098, 1, 1);

        var service = new FarePolicyService(_fixture.Context);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.UpdatePolicyAsync(policy));
    }

    // Helper: Create unique fare product
    private static string CreateUniqueProduct()
    {
        return $"T{Guid.NewGuid():N}"[..20].ToUpperInvariant();
    }

    // Helper: Create fare policy
    private static FarePolicy CreatePolicy(string? product = null)
    {
        return new FarePolicy
        {
            PolicyName = $"Integration Policy {Guid.NewGuid():N}",
            FareProduct = product ?? CreateUniqueProduct(),
            EffectiveFrom = new DateTime(2099, 1, 1),
            EffectiveTo = new DateTime(2099, 12, 31),
            IsActive = true
        };
    }

    // Helper: Remove test policies
    private async Task CleanupAsync(params int[] policyIds)
    {
        if (policyIds.Length == 0)
        {
            return;
        }

        var policies = await _fixture.Context.FarePolicies
            .Where(p => policyIds.Contains(p.Id))
            .ToListAsync();

        _fixture.Context.FarePolicies.RemoveRange(policies);

        await _fixture.Context.SaveChangesAsync();
    }
}
