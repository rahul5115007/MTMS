
using Microsoft.EntityFrameworkCore;
using MTMS.Domain.Entities;
using MTMS.Infrastructure.Services;
using MTMS.IntegrationTests.Fixtures;

namespace MTMS.IntegrationTests;

public class FareSlabIntegrationTests : IClassFixture<SqlServerFixture>
{
    private readonly SqlServerFixture _fixture;

    public FareSlabIntegrationTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
    }

    // 1. Get all slabs belonging to a policy
    [Fact]
    public async Task GetSlabsByPolicyAsync_ReturnsPolicySlabs()
    {
        var policy = CreatePolicy();
        var slab = CreateSlab(policy);

        try
        {
            await SavePolicyWithSlabsAsync(policy, slab);

            var service = new FareSlabService(_fixture.Context);

            var results = await service.GetSlabsByPolicyAsync(policy.Id);

            Assert.Contains(results, s => s.Id == slab.Id);
        }
        finally
        {
            await CleanupAsync(policy.Id);
        }
    }

    // 2. Get slab by ID
    [Fact]
    public async Task GetSlabByIdAsync_ReturnsCorrectSlab()
    {
        var policy = CreatePolicy();
        var slab = CreateSlab(policy);

        try
        {
            await SavePolicyWithSlabsAsync(policy, slab);

            var service = new FareSlabService(_fixture.Context);

            var result = await service.GetSlabByIdAsync(slab.Id);

            Assert.NotNull(result);
            Assert.Equal(slab.Id, result.Id);
            Assert.Equal(policy.Id, result.FarePolicyId);
        }
        finally
        {
            await CleanupAsync(policy.Id);
        }
    }

    // 3. Add a new slab
    [Fact]
    public async Task AddSlabAsync_SavesSlabToSqlServer()
    {
        var policy = CreatePolicy();

        try
        {
            _fixture.Context.FarePolicies.Add(policy);
            await _fixture.Context.SaveChangesAsync();

            var slab = CreateSlab(policy);

            var service = new FareSlabService(_fixture.Context);

            await service.AddSlabAsync(slab);

            var savedSlab = await _fixture.Context.FareSlabs
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == slab.Id);

            Assert.NotNull(savedSlab);
            Assert.Equal(0m, savedSlab.MinimumDistanceKm);
            Assert.Equal(2m, savedSlab.MaximumDistanceKm);
            Assert.Equal(10m, savedSlab.WeekdayFare);
            Assert.Equal(15m, savedSlab.SundayHolidayFare);
        }
        finally
        {
            await CleanupAsync(policy.Id);
        }
    }

    // 4. Update an existing slab
    [Fact]
    public async Task UpdateSlabAsync_UpdatesSlabInSqlServer()
    {
        var policy = CreatePolicy();
        var slab = CreateSlab(policy);

        try
        {
            await SavePolicyWithSlabsAsync(policy, slab);

            var updatedSlab = new FareSlab
            {
                Id = slab.Id,
                FarePolicyId = policy.Id,
                MinimumDistanceKm = 0,
                MaximumDistanceKm = 3,
                WeekdayFare = 20,
                SundayHolidayFare = 25
            };

            var service = new FareSlabService(_fixture.Context);

            await service.UpdateSlabAsync(updatedSlab);

            var savedSlab = await _fixture.Context.FareSlabs
                .AsNoTracking()
                .FirstAsync(s => s.Id == slab.Id);

            Assert.Equal(3m, savedSlab.MaximumDistanceKm);
            Assert.Equal(20m, savedSlab.WeekdayFare);
            Assert.Equal(25m, savedSlab.SundayHolidayFare);
        }
        finally
        {
            await CleanupAsync(policy.Id);
        }
    }

    // 5. Delete a slab
    [Fact]
    public async Task DeleteSlabAsync_RemovesSlabFromSqlServer()
    {
        var policy = CreatePolicy();
        var slab = CreateSlab(policy);

        try
        {
            await SavePolicyWithSlabsAsync(policy, slab);

            var service = new FareSlabService(_fixture.Context);

            await service.DeleteSlabAsync(slab.Id);

            var deletedSlab = await _fixture.Context.FareSlabs
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == slab.Id);

            Assert.Null(deletedSlab);
        }
        finally
        {
            await CleanupAsync(policy.Id);
        }
    }

    // 6. Reject invalid policy ID
    [Fact]
    public async Task AddSlabAsync_InvalidPolicyId_ThrowsException()
    {
        var slab = new FareSlab
        {
            FarePolicyId = 0,
            MinimumDistanceKm = 0,
            MaximumDistanceKm = 2,
            WeekdayFare = 10,
            SundayHolidayFare = 15
        };

        var service = new FareSlabService(_fixture.Context);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.AddSlabAsync(slab));
    }

    // 7. Reject negative minimum distance
    [Fact]
    public async Task AddSlabAsync_NegativeMinimumDistance_ThrowsException()
    {
        var policy = CreatePolicy();

        try
        {
            await SavePolicyWithSlabsAsync(policy);

            var slab = CreateSlab(policy);
            slab.MinimumDistanceKm = -1;

            var service = new FareSlabService(_fixture.Context);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.AddSlabAsync(slab));
        }
        finally
        {
            await CleanupAsync(policy.Id);
        }
    }

    // 8. Reject maximum distance less than or equal to minimum
    [Fact]
    public async Task AddSlabAsync_InvalidMaximumDistance_ThrowsException()
    {
        var policy = CreatePolicy();

        try
        {
            await SavePolicyWithSlabsAsync(policy);

            var slab = CreateSlab(policy);
            slab.MinimumDistanceKm = 2;
            slab.MaximumDistanceKm = 2;

            var service = new FareSlabService(_fixture.Context);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.AddSlabAsync(slab));
        }
        finally
        {
            await CleanupAsync(policy.Id);
        }
    }

    // 9. Reject fare greater than maximum allowed amount
    [Fact]
    public async Task AddSlabAsync_ExcessiveFare_ThrowsException()
    {
        var policy = CreatePolicy();

        try
        {
            await SavePolicyWithSlabsAsync(policy);

            var slab = CreateSlab(policy);
            slab.WeekdayFare = 10001;

            var service = new FareSlabService(_fixture.Context);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.AddSlabAsync(slab));
        }
        finally
        {
            await CleanupAsync(policy.Id);
        }
    }

    // 10. Reject negative fare
    [Fact]
    public async Task AddSlabAsync_NegativeFare_ThrowsException()
    {
        var policy = CreatePolicy();

        try
        {
            await SavePolicyWithSlabsAsync(policy);

            var slab = CreateSlab(policy);
            slab.SundayHolidayFare = -1;

            var service = new FareSlabService(_fixture.Context);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.AddSlabAsync(slab));
        }
        finally
        {
            await CleanupAsync(policy.Id);
        }
    }

    // 11. Reject nonexistent fare policy
    [Fact]
    public async Task AddSlabAsync_NonexistentPolicy_ThrowsException()
    {
        var slab = new FareSlab
        {
            FarePolicyId = int.MaxValue,
            MinimumDistanceKm = 0,
            MaximumDistanceKm = 2,
            WeekdayFare = 10,
            SundayHolidayFare = 15
        };

        var service = new FareSlabService(_fixture.Context);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.AddSlabAsync(slab));
    }

    // 12. Reject overlapping distance ranges
    [Fact]
    public async Task AddSlabAsync_OverlappingRange_ThrowsException()
    {
        var policy = CreatePolicy();
        var existingSlab = CreateSlab(policy);

        try
        {
            await SavePolicyWithSlabsAsync(policy, existingSlab);

            var newSlab = new FareSlab
            {
                FarePolicyId = policy.Id,
                MinimumDistanceKm = 1,
                MaximumDistanceKm = 3,
                WeekdayFare = 20,
                SundayHolidayFare = 25
            };

            var service = new FareSlabService(_fixture.Context);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.AddSlabAsync(newSlab));
        }
        finally
        {
            await CleanupAsync(policy.Id);
        }
    }

    // 13. Allow adjacent distance ranges
    [Fact]
    public async Task AddSlabAsync_AdjacentRange_SavesSuccessfully()
    {
        var policy = CreatePolicy();
        var firstSlab = CreateSlab(policy);

        try
        {
            await SavePolicyWithSlabsAsync(policy, firstSlab);

            var secondSlab = new FareSlab
            {
                FarePolicyId = policy.Id,
                MinimumDistanceKm = 2,
                MaximumDistanceKm = 5,
                WeekdayFare = 20,
                SundayHolidayFare = 25
            };

            var service = new FareSlabService(_fixture.Context);

            await service.AddSlabAsync(secondSlab);

            Assert.True(secondSlab.Id > 0);
        }
        finally
        {
            await CleanupAsync(policy.Id);
        }
    }

    // 14. Reject overlap with an unlimited slab
    [Fact]
    public async Task AddSlabAsync_ExistingUnlimitedSlab_RejectsNewRange()
    {
        var policy = CreatePolicy();

        var existingSlab = new FareSlab
        {
            FarePolicyId = policy.Id,
            MinimumDistanceKm = 2,
            MaximumDistanceKm = null,
            WeekdayFare = 20,
            SundayHolidayFare = 25
        };

        try
        {
            await SavePolicyWithSlabsAsync(policy, existingSlab);

            var newSlab = new FareSlab
            {
                FarePolicyId = policy.Id,
                MinimumDistanceKm = 5,
                MaximumDistanceKm = 8,
                WeekdayFare = 30,
                SundayHolidayFare = 35
            };

            var service = new FareSlabService(_fixture.Context);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.AddSlabAsync(newSlab));
        }
        finally
        {
            await CleanupAsync(policy.Id);
        }
    }

    // 15. Reject update when another slab overlaps
    [Fact]
    public async Task UpdateSlabAsync_OverlappingRange_ThrowsException()
    {
        var policy = CreatePolicy();

        var firstSlab = CreateSlab(policy);

        var secondSlab = new FareSlab
        {
            FarePolicyId = policy.Id,
            MinimumDistanceKm = 3,
            MaximumDistanceKm = 5,
            WeekdayFare = 20,
            SundayHolidayFare = 25
        };

        try
        {
            await SavePolicyWithSlabsAsync(
                policy,
                firstSlab,
                secondSlab);

            var update = new FareSlab
            {
                Id = firstSlab.Id,
                FarePolicyId = policy.Id,
                MinimumDistanceKm = 2,
                MaximumDistanceKm = 4,
                WeekdayFare = 15,
                SundayHolidayFare = 20
            };

            var service = new FareSlabService(_fixture.Context);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.UpdateSlabAsync(update));
        }
        finally
        {
            await CleanupAsync(policy.Id);
        }
    }

    // 16. Reject update when slab does not exist
    [Fact]
    public async Task UpdateSlabAsync_MissingSlab_ThrowsException()
    {
        var service = new FareSlabService(_fixture.Context);

        var slab = new FareSlab
        {
            Id = int.MaxValue,
            FarePolicyId = 1,
            MinimumDistanceKm = 0,
            MaximumDistanceKm = 2,
            WeekdayFare = 10,
            SundayHolidayFare = 15
        };

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => service.UpdateSlabAsync(slab));
    }

    // 17. Reject deletion when slab does not exist
    [Fact]
    public async Task DeleteSlabAsync_MissingSlab_ThrowsException()
    {
        var service = new FareSlabService(_fixture.Context);

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => service.DeleteSlabAsync(int.MaxValue));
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

    private static FareSlab CreateSlab(FarePolicy policy)
    {
        return new FareSlab
        {
            FarePolicy = policy,
            FarePolicyId = policy.Id,
            MinimumDistanceKm = 0,
            MaximumDistanceKm = 2,
            WeekdayFare = 10,
            SundayHolidayFare = 15
        };
    }

    private async Task SavePolicyWithSlabsAsync(
        FarePolicy policy,
        params FareSlab[] slabs)
    {
        _fixture.Context.FarePolicies.Add(policy);

        await _fixture.Context.SaveChangesAsync();

        foreach (var slab in slabs)
        {
            slab.FarePolicyId = policy.Id;
            slab.FarePolicy = policy;
        }

        if (slabs.Length > 0)
        {
            _fixture.Context.FareSlabs.AddRange(slabs);
            await _fixture.Context.SaveChangesAsync();
        }
    }

    private async Task CleanupAsync(int policyId)
    {
        var policy = await _fixture.Context.FarePolicies
            .FirstOrDefaultAsync(p => p.Id == policyId);

        if (policy == null)
        {
            return;
        }

        var slabs = await _fixture.Context.FareSlabs
            .Where(s => s.FarePolicyId == policyId)
            .ToListAsync();

        _fixture.Context.FareSlabs.RemoveRange(slabs);
        await _fixture.Context.SaveChangesAsync();

        _fixture.Context.FarePolicies.Remove(policy);
        await _fixture.Context.SaveChangesAsync();
    }
}
