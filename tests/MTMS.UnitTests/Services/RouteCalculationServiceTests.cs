using Microsoft.EntityFrameworkCore;
using MTMS.Domain.Entities;
using MTMS.Infrastructure.Data;
using MTMS.Infrastructure.Services;

namespace MTMS.UnitTests.Services;

public class RouteCalculationServiceTests
{
    [Fact]
    public async Task CalculateShortestRouteAsync_ShouldReturnShortestPath()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<MTMSDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        using var context = new MTMSDbContext(options);

        var stationA = new Station
        {
            StationCode = "A",
            StationName = "Station A",
            IsActive = true
        };

        var stationB = new Station
        {
            StationCode = "B",
            StationName = "Station B",
            IsActive = true
        };

        var stationC = new Station
        {
            StationCode = "C",
            StationName = "Station C",
            IsActive = true
        };

        var stationD = new Station
        {
            StationCode = "D",
            StationName = "Station D",
            IsActive = true
        };

        context.Stations.AddRange(
            stationA, stationB, stationC, stationD);

        await context.SaveChangesAsync();

        context.StationRoutes.AddRange(
            new StationRoute
            {
                FromStationId = stationA.Id,
                ToStationId = stationB.Id,
                DistanceKm = 1.0m,
                IsActive = true
            },
            new StationRoute
            {
                FromStationId = stationB.Id,
                ToStationId = stationD.Id,
                DistanceKm = 2.0m,
                IsActive = true
            },
            new StationRoute
            {
                FromStationId = stationA.Id,
                ToStationId = stationC.Id,
                DistanceKm = 1.0m,
                IsActive = true
            },
            new StationRoute
            {
                FromStationId = stationC.Id,
                ToStationId = stationD.Id,
                DistanceKm = 1.0m,
                IsActive = true
            });

        await context.SaveChangesAsync();

        var service = new RouteCalculationService(context);

        // Act
        var result = await service.CalculateShortestRouteAsync(
            stationA.Id,
            stationD.Id);

        // Assert
        Assert.NotNull(result);

        Assert.Equal(2.0m, result.TotalDistanceKm);

        Assert.Equal(
            new[] { stationA.Id, stationC.Id, stationD.Id },
            result.StationIds);
    }

    [Fact]
    public async Task CalculateShortestRouteAsync_ShouldWorkInReverseDirection()
    {
        var options = new DbContextOptionsBuilder<MTMSDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        using var context = new MTMSDbContext(options);

        var stationA = new Station
        {
            StationCode = "A",
            StationName = "Station A",
            IsActive = true
        };

        var stationB = new Station
        {
            StationCode = "B",
            StationName = "Station B",
            IsActive = true
        };

        context.Stations.AddRange(stationA, stationB);
        await context.SaveChangesAsync();

        context.StationRoutes.Add(new StationRoute
        {
            FromStationId = stationA.Id,
            ToStationId = stationB.Id,
            DistanceKm = 1.5m,
            IsActive = true
        });

        await context.SaveChangesAsync();

        var service = new RouteCalculationService(context);

        var result = await service.CalculateShortestRouteAsync(
            stationB.Id,
            stationA.Id);

        Assert.NotNull(result);
        Assert.Equal(1.5m, result.TotalDistanceKm);
        Assert.Equal(
            new[] { stationB.Id, stationA.Id },
            result.StationIds);
    }

    [Fact]
    public async Task CalculateShortestRouteAsync_ShouldReturnZeroForSameStation()
    {
        var options = new DbContextOptionsBuilder<MTMSDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        using var context = new MTMSDbContext(options);

        var station = new Station
        {
            StationCode = "A",
            StationName = "Station A",
            IsActive = true
        };

        context.Stations.Add(station);
        await context.SaveChangesAsync();

        var service = new RouteCalculationService(context);

        var result = await service.CalculateShortestRouteAsync(
            station.Id,
            station.Id);

        Assert.NotNull(result);
        Assert.Equal(0m, result.TotalDistanceKm);
        Assert.Single(result.StationIds);
        Assert.Equal(station.Id, result.StationIds[0]);
    }
    [Fact]
    public async Task CalculateShortestRouteAsync_ShouldReturnNullWhenNoRouteExists()
    {
        var options = new DbContextOptionsBuilder<MTMSDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        using var context = new MTMSDbContext(options);

        var stationA = new Station
        {
            StationCode = "A",
            StationName = "Station A",
            IsActive = true
        };

        var stationB = new Station
        {
            StationCode = "B",
            StationName = "Station B",
            IsActive = true
        };

        context.Stations.AddRange(stationA, stationB);
        await context.SaveChangesAsync();

        var service = new RouteCalculationService(context);

        var result = await service.CalculateShortestRouteAsync(
            stationA.Id,
            stationB.Id);

        Assert.Null(result);
    }
    [Fact]
    public async Task CalculateShortestRouteAsync_ShouldIgnoreInactiveRoutes()
    {
        var options = new DbContextOptionsBuilder<MTMSDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        using var context = new MTMSDbContext(options);

        var stationA = new Station
        {
            StationCode = "A",
            StationName = "Station A",
            IsActive = true
        };

        var stationB = new Station
        {
            StationCode = "B",
            StationName = "Station B",
            IsActive = true
        };

        context.Stations.AddRange(stationA, stationB);
        await context.SaveChangesAsync();

        context.StationRoutes.Add(new StationRoute
        {
            FromStationId = stationA.Id,
            ToStationId = stationB.Id,
            DistanceKm = 2.0m,
            IsActive = false
        });

        await context.SaveChangesAsync();

        var service = new RouteCalculationService(context);

        var result = await service.CalculateShortestRouteAsync(
            stationA.Id,
            stationB.Id);

        Assert.Null(result);
    }
    [Fact]
    public async Task CalculateShortestRouteAsync_ShouldReturnNullForInactiveStation()
    {
        var options = new DbContextOptionsBuilder<MTMSDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        using var context = new MTMSDbContext(options);

        var stationA = new Station
        {
            StationCode = "A",
            StationName = "Station A",
            IsActive = true
        };

        var stationB = new Station
        {
            StationCode = "B",
            StationName = "Station B",
            IsActive = false
        };

        context.Stations.AddRange(stationA, stationB);
        await context.SaveChangesAsync();

        var service = new RouteCalculationService(context);

        var result = await service.CalculateShortestRouteAsync(
            stationA.Id,
            stationB.Id);

        Assert.Null(result);
    }
}