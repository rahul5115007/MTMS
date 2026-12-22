
using Microsoft.EntityFrameworkCore;
using MTMS.Domain.Entities;
using MTMS.Infrastructure.Data;
using MTMS.Infrastructure.Services;

namespace MTMS.UnitTests.Services;

public class FareCalculationServiceTests
{
    private async Task<(MTMSDbContext Context,
        FareCalculationService Service)> CreateTestEnvironmentAsync()
    {
        var options = new DbContextOptionsBuilder<MTMSDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var context = new MTMSDbContext(options);

        var stationA = new Station
        {
            Id = 1,
            StationCode = "A",
            StationName = "Station A",
            IsActive = true
        };

        var stationB = new Station
        {
            Id = 2,
            StationCode = "B",
            StationName = "Station B",
            IsActive = true
        };

        context.Stations.AddRange(stationA, stationB);

        context.StationRoutes.Add(new StationRoute
        {
            FromStationId = 1,
            ToStationId = 2,
            DistanceKm = 2.00m,
            IsActive = true
        });

        var standardPolicy = new FarePolicy
        {
            Id = 1,
            PolicyName = "Standard Test Policy",
            FareProduct = "Standard",
            EffectiveFrom = new DateTime(2026, 1, 1),
            IsActive = true
        };

        standardPolicy.FareSlabs.Add(new FareSlab
        {
            Id = 1,
            FarePolicyId = 1,
            MinimumDistanceKm = 0,
            MaximumDistanceKm = 2,
            WeekdayFare = 11,
            SundayHolidayFare = 11
        });

        standardPolicy.FareSlabs.Add(new FareSlab
        {
            Id = 2,
            FarePolicyId = 1,
            MinimumDistanceKm = 2,
            MaximumDistanceKm = null,
            WeekdayFare = 22,
            SundayHolidayFare = 12
        });

        var airportPolicy = new FarePolicy
        {
            Id = 2,
            PolicyName = "Airport Express Test Policy",
            FareProduct = "Airport Express",
            EffectiveFrom = new DateTime(2026, 1, 1),
            IsActive = true
        };

        airportPolicy.FareSlabs.Add(new FareSlab
        {
            Id = 3,
            FarePolicyId = 2,
            MinimumDistanceKm = 0,
            MaximumDistanceKm = null,
            WeekdayFare = 30,
            SundayHolidayFare = 25
        });

        context.FarePolicies.AddRange(
            standardPolicy,
            airportPolicy);

        await context.SaveChangesAsync();

        var routeService = new RouteCalculationService(context);

        var fareService = new FareCalculationService(
            context,
            routeService);

        return (context, fareService);
    }

    [Fact]
    public async Task CalculateFare_Weekday_ReturnsWeekdayFare()
    {
        var (context, service) = await CreateTestEnvironmentAsync();

        using (context)
        {
            var result = await service.CalculateFareAsync(
                1, 2, new DateTime(2026, 12, 21));

            Assert.NotNull(result);
            Assert.Equal(2.00m, result.TotalDistanceKm);
            Assert.Equal(11m, result.FareAmount);
            Assert.Equal("Weekday", result.FareCategory);
            Assert.Equal("Standard", result.FareProduct);
        }
    }

    [Fact]
    public async Task CalculateFare_Sunday_ReturnsSundayHolidayFare()
    {
        var (context, service) = await CreateTestEnvironmentAsync();

        using (context)
        {
            var result = await service.CalculateFareAsync(
                1, 2, new DateTime(2026, 12, 20));

            Assert.NotNull(result);
            Assert.Equal(11m, result.FareAmount);
            Assert.Equal("Sunday/Holiday", result.FareCategory);
        }
    }

    [Fact]
    public async Task CalculateFare_ActiveNationalHoliday_ReturnsHolidayFare()
    {
        var (context, service) = await CreateTestEnvironmentAsync();

        using (context)
        {
            context.HolidayCalendars.Add(new HolidayCalendar
            {
                HolidayName = "Test National Holiday",
                HolidayDate = new DateTime(2026, 12, 21),
                HolidayType = "National",
                IsActive = true
            });

            await context.SaveChangesAsync();

            var result = await service.CalculateFareAsync(
                1, 2, new DateTime(2026, 12, 21));

            Assert.NotNull(result);
            Assert.Equal(11m, result.FareAmount);
            Assert.Equal("Sunday/Holiday", result.FareCategory);
        }
    }

    [Fact]
    public async Task CalculateFare_InactiveHoliday_ReturnsWeekdayFare()
    {
        var (context, service) = await CreateTestEnvironmentAsync();

        using (context)
        {
            context.HolidayCalendars.Add(new HolidayCalendar
            {
                HolidayName = "Inactive Test Holiday",
                HolidayDate = new DateTime(2026, 12, 21),
                HolidayType = "National",
                IsActive = false
            });

            await context.SaveChangesAsync();

            var result = await service.CalculateFareAsync(
                1, 2, new DateTime(2026, 12, 21));

            Assert.NotNull(result);
            Assert.Equal(11m, result.FareAmount);
            Assert.Equal("Weekday", result.FareCategory);
        }
    }

    [Fact]
    public async Task CalculateFare_AirportExpress_UsesAirportPolicy()
    {
        var (context, service) = await CreateTestEnvironmentAsync();

        using (context)
        {
            var result = await service.CalculateFareAsync(
                1,
                2,
                new DateTime(2026, 12, 21),
                "Airport Express");

            Assert.NotNull(result);
            Assert.Equal("Airport Express", result.FareProduct);
            Assert.Equal("Airport Express Test Policy", result.PolicyName);
            Assert.Equal(30m, result.FareAmount);
        }
    }

    [Fact]
    public async Task CalculateFare_NoActiveRoute_ReturnsNull()
    {
        var (context, service) = await CreateTestEnvironmentAsync();

        using (context)
        {
            var route = await context.StationRoutes.FirstAsync();
            route.IsActive = false;

            await context.SaveChangesAsync();

            var result = await service.CalculateFareAsync(
                1, 2, new DateTime(2026, 12, 21));

            Assert.Null(result);
        }
    }

    [Fact]
    public async Task CalculateFare_NoMatchingPolicy_ReturnsNull()
    {
        var (context, service) = await CreateTestEnvironmentAsync();

        using (context)
        {
            var result = await service.CalculateFareAsync(
                1,
                2,
                new DateTime(2026, 12, 21),
                "Unknown Product");

            Assert.Null(result);
        }
    }

    [Fact]
    public async Task CalculateFare_NoMatchingSlab_ReturnsNull()
    {
        var (context, service) = await CreateTestEnvironmentAsync();

        using (context)
        {
            var finalSlab = await context.FareSlabs
                .FirstAsync(s => s.Id == 2);

            context.FareSlabs.Remove(finalSlab);

            var route = await context.StationRoutes.FirstAsync();
            route.DistanceKm = 6.00m;

            await context.SaveChangesAsync();

            var result = await service.CalculateFareAsync(
                1, 2, new DateTime(2026, 12, 21));

            Assert.Null(result);
        }
    }
}
