
using MTMS.Domain.Entities;
using MTMS.Infrastructure.Services;
using MTMS.IntegrationTests.Fixtures;
using Xunit;

namespace MTMS.IntegrationTests;

public class StationRouteIntegrationTests
    : IClassFixture<SqlServerFixture>
{
    private readonly SqlServerFixture _fixture;

    public StationRouteIntegrationTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
    }

    private Station CreateStation(string name)
    {
        return new Station
        {
            StationCode = $"S{Guid.NewGuid():N}"[..8],
            StationName = name,
            IsActive = true
        };
    }

    private async Task<(Station From, Station To)> CreateStationsAsync()
    {
        var from = CreateStation($"From_{Guid.NewGuid():N}"[..15]);
        var to = CreateStation($"To_{Guid.NewGuid():N}"[..15]);

        _fixture.Context.Stations.AddRange(from, to);
        await _fixture.Context.SaveChangesAsync();

        return (from, to);
    }

    private async Task CleanupAsync(params int[] stationIds)
    {
        var routes = _fixture.Context.StationRoutes
            .Where(r =>
                stationIds.Contains(r.FromStationId) ||
                stationIds.Contains(r.ToStationId));

        _fixture.Context.StationRoutes.RemoveRange(routes);

        var stations = _fixture.Context.Stations
            .Where(s => stationIds.Contains(s.Id));

        _fixture.Context.Stations.RemoveRange(stations);

        await _fixture.Context.SaveChangesAsync();
    }

    private StationRoute CreateRoute(int fromId, int toId)
    {
        return new StationRoute
        {
            FromStationId = fromId,
            ToStationId = toId,
            DistanceKm = 5.5m,
            IsActive = true
        };
    }

    [Fact]
    public async Task AddRouteAsync_SavesRouteToSqlServer()
    {
        var (from, to) = await CreateStationsAsync();

        try
        {
            var route = CreateRoute(from.Id, to.Id);
            var service = new StationRouteService(_fixture.Context);

            await service.AddRouteAsync(route);

            Assert.True(route.Id > 0);

            var saved = await _fixture.Context.StationRoutes.FindAsync(route.Id);

            Assert.NotNull(saved);
            Assert.Equal(from.Id, saved.FromStationId);
            Assert.Equal(to.Id, saved.ToStationId);
            Assert.Equal(5.5m, saved.DistanceKm);
            Assert.True(saved.IsActive);
        }
        finally
        {
            await CleanupAsync(from.Id, to.Id);
        }
    }

    [Fact]
    public async Task GetRouteByIdAsync_ReturnsCorrectRoute()
    {
        var (from, to) = await CreateStationsAsync();

        try
        {
            var route = CreateRoute(from.Id, to.Id);
            _fixture.Context.StationRoutes.Add(route);
            await _fixture.Context.SaveChangesAsync();

            var service = new StationRouteService(_fixture.Context);

            var result = await service.GetRouteByIdAsync(route.Id);

            Assert.NotNull(result);
            Assert.Equal(route.Id, result.Id);
            Assert.NotNull(result.FromStation);
            Assert.NotNull(result.ToStation);
            Assert.Equal(from.StationName, result.FromStation.StationName);
            Assert.Equal(to.StationName, result.ToStation.StationName);
        }
        finally
        {
            await CleanupAsync(from.Id, to.Id);
        }
    }

    [Fact]
    public async Task GetAllRoutesAsync_ReturnsRoutesWithStations()
    {
        var (from, to) = await CreateStationsAsync();

        try
        {
            var route = CreateRoute(from.Id, to.Id);
            _fixture.Context.StationRoutes.Add(route);
            await _fixture.Context.SaveChangesAsync();

            var service = new StationRouteService(_fixture.Context);

            var result = await service.GetAllRoutesAsync();

            var savedRoute = result.FirstOrDefault(r => r.Id == route.Id);

            Assert.NotNull(savedRoute);
            Assert.NotNull(savedRoute.FromStation);
            Assert.NotNull(savedRoute.ToStation);
            Assert.Equal(from.Id, savedRoute.FromStationId);
            Assert.Equal(to.Id, savedRoute.ToStationId);
        }
        finally
        {
            await CleanupAsync(from.Id, to.Id);
        }
    }

    [Fact]
    public async Task UpdateRouteAsync_UpdatesRouteInSqlServer()
    {
        var (from, to) = await CreateStationsAsync();

        try
        {
            var route = CreateRoute(from.Id, to.Id);
            _fixture.Context.StationRoutes.Add(route);
            await _fixture.Context.SaveChangesAsync();

            var service = new StationRouteService(_fixture.Context);

            route.DistanceKm = 8.5m;
            route.IsActive = false;

            await service.UpdateRouteAsync(route);

            var updated = await _fixture.Context.StationRoutes
                .FindAsync(route.Id);

            Assert.NotNull(updated);
            Assert.Equal(8.5m, updated.DistanceKm);
            Assert.False(updated.IsActive);
        }
        finally
        {
            await CleanupAsync(from.Id, to.Id);
        }
    }

    [Fact]
    public async Task DeactivateRouteAsync_SetsRouteInactive()
    {
        var (from, to) = await CreateStationsAsync();

        try
        {
            var route = CreateRoute(from.Id, to.Id);
            _fixture.Context.StationRoutes.Add(route);
            await _fixture.Context.SaveChangesAsync();

            var service = new StationRouteService(_fixture.Context);

            await service.DeactivateRouteAsync(route.Id);

            var deactivated = await _fixture.Context.StationRoutes
                .FindAsync(route.Id);

            Assert.NotNull(deactivated);
            Assert.False(deactivated.IsActive);
        }
        finally
        {
            await CleanupAsync(from.Id, to.Id);
        }
    }

    [Fact]
    public async Task AddRouteAsync_ReverseDuplicateRoute_ThrowsException()
    {
        var (from, to) = await CreateStationsAsync();

        try
        {
            var firstRoute = CreateRoute(from.Id, to.Id);
            _fixture.Context.StationRoutes.Add(firstRoute);
            await _fixture.Context.SaveChangesAsync();

            var duplicateRoute = CreateRoute(to.Id, from.Id);
            var service = new StationRouteService(_fixture.Context);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.AddRouteAsync(duplicateRoute));
        }
        finally
        {
            await CleanupAsync(from.Id, to.Id);
        }
    }

    [Fact]
    public async Task AddRouteAsync_InvalidOriginId_ThrowsException()
    {
        var (_, to) = await CreateStationsAsync();

        try
        {
            var route = CreateRoute(0, to.Id);
            var service = new StationRouteService(_fixture.Context);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.AddRouteAsync(route));
        }
        finally
        {
            await CleanupAsync(to.Id);
        }
    }

    [Fact]
    public async Task AddRouteAsync_SameOriginAndDestination_ThrowsException()
    {
        var (from, to) = await CreateStationsAsync();

        try
        {
            var route = CreateRoute(from.Id, from.Id);
            var service = new StationRouteService(_fixture.Context);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.AddRouteAsync(route));
        }
        finally
        {
            await CleanupAsync(from.Id, to.Id);
        }
    }

    [Fact]
    public async Task AddRouteAsync_ZeroDistance_ThrowsException()
    {
        var (from, to) = await CreateStationsAsync();

        try
        {
            var route = CreateRoute(from.Id, to.Id);
            route.DistanceKm = 0;

            var service = new StationRouteService(_fixture.Context);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.AddRouteAsync(route));
        }
        finally
        {
            await CleanupAsync(from.Id, to.Id);
        }
    }

    [Fact]
    public async Task AddRouteAsync_ExcessiveDistance_ThrowsException()
    {
        var (from, to) = await CreateStationsAsync();

        try
        {
            var route = CreateRoute(from.Id, to.Id);
            route.DistanceKm = 1001;

            var service = new StationRouteService(_fixture.Context);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.AddRouteAsync(route));
        }
        finally
        {
            await CleanupAsync(from.Id, to.Id);
        }
    }

    [Fact]
    public async Task AddRouteAsync_InactiveStation_ThrowsException()
    {
        var (from, to) = await CreateStationsAsync();

        try
        {
            from.IsActive = false;
            await _fixture.Context.SaveChangesAsync();

            var route = CreateRoute(from.Id, to.Id);
            var service = new StationRouteService(_fixture.Context);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.AddRouteAsync(route));
        }
        finally
        {
            await CleanupAsync(from.Id, to.Id);
        }
    }

    [Fact]
    public async Task AddRouteAsync_NonexistentStation_ThrowsException()
    {
        var (_, to) = await CreateStationsAsync();

        try
        {
            var route = CreateRoute(int.MaxValue, to.Id);
            var service = new StationRouteService(_fixture.Context);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.AddRouteAsync(route));
        }
        finally
        {
            await CleanupAsync(to.Id);
        }
    }

    [Fact]
    public async Task UpdateRouteAsync_ReverseDuplicateRoute_ThrowsException()
    {
        var (from, to) = await CreateStationsAsync();
        var third = CreateStation($"Third_{Guid.NewGuid():N}"[..15]);

        _fixture.Context.Stations.Add(third);
        await _fixture.Context.SaveChangesAsync();

        try
        {
            var firstRoute = CreateRoute(from.Id, to.Id);
            var secondRoute = CreateRoute(from.Id, third.Id);

            _fixture.Context.StationRoutes.AddRange(firstRoute, secondRoute);
            await _fixture.Context.SaveChangesAsync();

            secondRoute.FromStationId = to.Id;
            secondRoute.ToStationId = from.Id;

            var service = new StationRouteService(_fixture.Context);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.UpdateRouteAsync(secondRoute));
        }
        finally
        {
            await CleanupAsync(from.Id, to.Id, third.Id);
        }
    }

    [Fact]
    public async Task UpdateRouteAsync_MissingRoute_ThrowsException()
    {
        var service = new StationRouteService(_fixture.Context);

        var route = new StationRoute
        {
            Id = int.MaxValue,
            FromStationId = 1,
            ToStationId = 2,
            DistanceKm = 5
        };

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => service.UpdateRouteAsync(route));
    }

    [Fact]
    public async Task DeactivateRouteAsync_MissingRoute_ThrowsException()
    {
        var service = new StationRouteService(_fixture.Context);

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => service.DeactivateRouteAsync(int.MaxValue));
    }

    [Fact]
    public async Task UpdateRouteAsync_InvalidDistance_ThrowsException()
    {
        var (from, to) = await CreateStationsAsync();

        try
        {
            var route = CreateRoute(from.Id, to.Id);
            _fixture.Context.StationRoutes.Add(route);
            await _fixture.Context.SaveChangesAsync();

            route.DistanceKm = -1;

            var service = new StationRouteService(_fixture.Context);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.UpdateRouteAsync(route));
        }
        finally
        {
            await CleanupAsync(from.Id, to.Id);
        }
    }
}
