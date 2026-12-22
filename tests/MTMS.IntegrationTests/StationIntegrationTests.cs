
using Microsoft.EntityFrameworkCore;
using MTMS.Domain.Entities;
using MTMS.Infrastructure.Data;
using MTMS.Infrastructure.Services;
using MTMS.IntegrationTests.Fixtures;

namespace MTMS.IntegrationTests;

public class StationIntegrationTests :
    IClassFixture<SqlServerFixture>
{
    private readonly SqlServerFixture _fixture;

    public StationIntegrationTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task AddStationAsync_SavesStationToSqlServer()
    {
        // Arrange
        var stationCode = $"T{Guid.NewGuid():N}"[..8];

        var station = new Station
        {
            StationCode = stationCode,
            StationName = "Integration Test Station",
            IsActive = true
        };

        var service = new StationService(_fixture.Context);

        // Act
        await service.AddStationAsync(station);

        // Assert
        var savedStation = await _fixture.Context.Stations
            .AsNoTracking()
            .FirstOrDefaultAsync(s =>
                s.StationCode == stationCode);

        Assert.NotNull(savedStation);
        Assert.Equal(stationCode, savedStation.StationCode);
        Assert.Equal("Integration Test Station",
            savedStation.StationName);
        Assert.True(savedStation.IsActive);

        // Cleanup
        var stationToDelete = await _fixture.Context.Stations
            .FirstAsync(s => s.Id == savedStation.Id);

        _fixture.Context.Stations.Remove(stationToDelete);
        await _fixture.Context.SaveChangesAsync();
    }
    [Fact]
    public async Task GetStationByIdAsync_ReturnsCorrectStation()
    {
        // Arrange
        var stationCode = $"T{Guid.NewGuid():N}"[..8];

        var station = new Station
        {
            StationCode = stationCode,
            StationName = "Retrieve Test Station",
            IsActive = true
        };

        await _fixture.Context.Stations.AddAsync(station);
        await _fixture.Context.SaveChangesAsync();

        var service = new StationService(_fixture.Context);

        try
        {
            // Act
            var result = await service.GetStationByIdAsync(station.Id);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(station.Id, result.Id);
            Assert.Equal(stationCode, result.StationCode);
            Assert.Equal("Retrieve Test Station", result.StationName);
        }
        finally
        {
            // Cleanup
            _fixture.Context.Stations.Remove(station);
            await _fixture.Context.SaveChangesAsync();
        }
    }
    [Fact]
    public async Task UpdateStationAsync_UpdatesStationInSqlServer()
    {
        // Arrange
        var station = new Station
        {
            StationCode = $"T{Guid.NewGuid():N}"[..8],
            StationName = "Original Station Name",
            IsActive = true
        };

        await _fixture.Context.Stations.AddAsync(station);
        await _fixture.Context.SaveChangesAsync();

        var service = new StationService(_fixture.Context);

        try
        {
            // Act
            station.StationName = "Updated Station Name";

            await service.UpdateStationAsync(station);

            // Assert
            var updatedStation = await _fixture.Context.Stations
                .AsNoTracking()
                .FirstAsync(s => s.Id == station.Id);

            Assert.Equal("Updated Station Name",
                updatedStation.StationName);
        }
        finally
        {
            // Cleanup
            _fixture.Context.Stations.Remove(station);
            await _fixture.Context.SaveChangesAsync();
        }
    }
    [Fact]
    public async Task DeactivateStationAsync_SetsStationInactive()
    {
        // Arrange
        var station = new Station
        {
            StationCode = $"T{Guid.NewGuid():N}"[..8],
            StationName = "Station To Deactivate",
            IsActive = true
        };

        await _fixture.Context.Stations.AddAsync(station);
        await _fixture.Context.SaveChangesAsync();

        var service = new StationService(_fixture.Context);

        try
        {
            // Act
            await service.DeactivateStationAsync(station.Id);

            // Assert
            var deactivatedStation = await _fixture.Context.Stations
                .AsNoTracking()
                .FirstAsync(s => s.Id == station.Id);

            Assert.False(deactivatedStation.IsActive);
        }
        finally
        {
            // Cleanup
            _fixture.Context.Stations.Remove(station);
            await _fixture.Context.SaveChangesAsync();
        }
    }
    [Fact]
    public async Task SearchStationsAsync_ReturnsMatchingStations()
    {
        // Arrange
        var station = new Station
        {
            StationCode = $"T{Guid.NewGuid():N}"[..8],
            StationName = "Integration Search Station",
            IsActive = true
        };

        await _fixture.Context.Stations.AddAsync(station);
        await _fixture.Context.SaveChangesAsync();

        var service = new StationService(_fixture.Context);

        try
        {
            // Act
            var results = await service.SearchStationsAsync(
                "Integration Search");

            // Assert
            Assert.Contains(results, s => s.Id == station.Id);
        }
        finally
        {
            // Cleanup
            _fixture.Context.Stations.Remove(station);
            await _fixture.Context.SaveChangesAsync();
        }
    }
}
