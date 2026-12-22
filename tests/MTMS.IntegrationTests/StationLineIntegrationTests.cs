
using Microsoft.EntityFrameworkCore;
using MTMS.Domain.Entities;
using MTMS.Infrastructure.Services;
using MTMS.IntegrationTests.Fixtures;

namespace MTMS.IntegrationTests;

public class StationLineIntegrationTests : IClassFixture<SqlServerFixture>
{
    private readonly SqlServerFixture _fixture;

    public StationLineIntegrationTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
    }

    // Test 1: Get all stations with their metro lines
    [Fact]
    public async Task GetAllStationsWithLinesAsync_ReturnsStationsWithLines()
    {
        var station = CreateStation();
        var line = CreateMetroLine();

        try
        {
            await AddStationAndLinesAsync(station, line);

            var service = new StationLineService(_fixture.Context);

            var results = await service.GetAllStationsWithLinesAsync();

            var result = Assert.Single(
                results.Where(s => s.Id == station.Id));

            Assert.Contains(
                result.StationLines,
                sl => sl.MetroLineId == line.Id);
        }
        finally
        {
            await CleanupAsync(
                new[] { station.Id },
                new[] { line.Id });
        }
    }

    // Test 2: Get one station with its assigned lines
    [Fact]
    public async Task GetStationWithLinesAsync_ReturnsCorrectStation()
    {
        var station = CreateStation();
        var line = CreateMetroLine();

        try
        {
            await AddStationAndLinesAsync(station, line);

            var service = new StationLineService(_fixture.Context);

            var result = await service.GetStationWithLinesAsync(station.Id);

            Assert.NotNull(result);
            Assert.Equal(station.Id, result.Id);
            Assert.Contains(
                result.StationLines,
                sl => sl.MetroLineId == line.Id);
        }
        finally
        {
            await CleanupAsync(
                new[] { station.Id },
                new[] { line.Id });
        }
    }

    // Test 3: Assigning lines replaces previous assignments
    [Fact]
    public async Task AssignLinesToStationAsync_ReplacesExistingAssignments()
    {
        var station = CreateStation();
        var oldLine = CreateMetroLine();
        var newLine = CreateMetroLine();

        try
        {
            await AddStationAndLinesAsync(station, oldLine, newLine);

            var service = new StationLineService(_fixture.Context);

            await service.AssignLinesToStationAsync(
                station.Id,
                new List<int> { newLine.Id });

            var assignments = await _fixture.Context.StationLines
                .Where(sl => sl.StationId == station.Id)
                .ToListAsync();

            Assert.Single(assignments);
            Assert.Equal(newLine.Id, assignments[0].MetroLineId);
        }
        finally
        {
            await CleanupAsync(
                new[] { station.Id },
                new[] { oldLine.Id, newLine.Id });
        }
    }

    // Test 4: Get stations belonging to a metro line
    [Fact]
    public async Task GetStationsByLineAsync_ReturnsMatchingStations()
    {
        var station = CreateStation();
        var line = CreateMetroLine();

        try
        {
            await AddStationAndLinesAsync(station, line);

            var service = new StationLineService(_fixture.Context);

            var results = await service.GetStationsByLineAsync(line.Id);

            Assert.Contains(results, s => s.Id == station.Id);
        }
        finally
        {
            await CleanupAsync(
                new[] { station.Id },
                new[] { line.Id });
        }
    }

    // Test 5: Get interchange stations
    [Fact]
    public async Task GetInterchangeStationsAsync_ReturnsStationsWithMultipleLines()
    {
        var station = CreateStation();
        var firstLine = CreateMetroLine();
        var secondLine = CreateMetroLine();

        try
        {
            await AddStationAndLinesAsync(
                station,
                firstLine,
                secondLine);

            var service = new StationLineService(_fixture.Context);

            var results = await service.GetInterchangeStationsAsync();

            var result = Assert.Single(
                results.Where(s => s.Id == station.Id));

            Assert.True(
                result.StationLines.Count(sl => sl.MetroLine.IsActive) >= 2);
        }
        finally
        {
            await CleanupAsync(
                new[] { station.Id },
                new[] { firstLine.Id, secondLine.Id });
        }
    }

    // Test 6: Duplicate metro line IDs are removed
    [Fact]
    public async Task AssignLinesToStationAsync_RemovesDuplicateLineIds()
    {
        var station = CreateStation();
        var line = CreateMetroLine();

        try
        {
            await AddStationAndLinesAsync(station, line);

            var service = new StationLineService(_fixture.Context);

            await service.AssignLinesToStationAsync(
                station.Id,
                new List<int> { line.Id, line.Id, line.Id });

            var assignments = await _fixture.Context.StationLines
                .Where(sl => sl.StationId == station.Id)
                .ToListAsync();

            Assert.Single(assignments);
        }
        finally
        {
            await CleanupAsync(
                new[] { station.Id },
                new[] { line.Id });
        }
    }

    // Test 7: Inactive station cannot receive line assignments
    [Fact]
    public async Task AssignLinesToStationAsync_InactiveStation_ThrowsException()
    {
        var station = CreateStation();
        station.IsActive = false;

        var line = CreateMetroLine();

        try
        {
            await AddStationAndLinesAsync(station, line);

            var service = new StationLineService(_fixture.Context);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.AssignLinesToStationAsync(
                    station.Id,
                    new List<int> { line.Id }));
        }
        finally
        {
            await CleanupAsync(
                new[] { station.Id },
                new[] { line.Id });
        }
    }

    // Test 8: Inactive metro line cannot be assigned
    [Fact]
    public async Task AssignLinesToStationAsync_InactiveLine_ThrowsException()
    {
        var station = CreateStation();
        var line = CreateMetroLine();
        line.IsActive = false;

        try
        {
            await AddStationAndLinesAsync(station, line);

            var service = new StationLineService(_fixture.Context);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.AssignLinesToStationAsync(
                    station.Id,
                    new List<int> { line.Id }));
        }
        finally
        {
            await CleanupAsync(
                new[] { station.Id },
                new[] { line.Id });
        }
    }

    // Test 9: Invalid metro line ID is rejected
    [Fact]
    public async Task AssignLinesToStationAsync_InvalidLineId_ThrowsException()
    {
        var station = CreateStation();

        try
        {
            _fixture.Context.Stations.Add(station);
            await _fixture.Context.SaveChangesAsync();

            var service = new StationLineService(_fixture.Context);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.AssignLinesToStationAsync(
                    station.Id,
                    new List<int> { -1 }));
        }
        finally
        {
            await CleanupAsync(
                new[] { station.Id },
                Array.Empty<int>());
        }
    }

    // Test 10: Null metro line selection is rejected
    [Fact]
    public async Task AssignLinesToStationAsync_NullSelection_ThrowsException()
    {
        var service = new StationLineService(_fixture.Context);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.AssignLinesToStationAsync(
                1,
                null!));
    }

    // Helper: Create a station with unique test data
    private static Station CreateStation()
    {
        return new Station
        {
            StationCode = $"S{Guid.NewGuid():N}"[..10].ToUpperInvariant(),
            StationName = $"Integration Station {Guid.NewGuid():N}",
            IsActive = true
        };
    }

    // Helper: Create a metro line with unique test data
    private static MetroLine CreateMetroLine()
    {
        return new MetroLine
        {
            LineCode = $"L{Guid.NewGuid():N}"[..10].ToUpperInvariant(),
            LineName = $"Integration Line {Guid.NewGuid():N}",
            IsActive = true
        };
    }

    // Helper: Save station, lines and their assignments
    private async Task AddStationAndLinesAsync(
        Station station,
        params MetroLine[] lines)
    {
        _fixture.Context.Stations.Add(station);
        _fixture.Context.MetroLines.AddRange(lines);

        await _fixture.Context.SaveChangesAsync();

        foreach (var line in lines)
        {
            _fixture.Context.StationLines.Add(new StationLine
            {
                StationId = station.Id,
                MetroLineId = line.Id
            });
        }

        await _fixture.Context.SaveChangesAsync();
    }

    // Helper: Remove test data
    private async Task CleanupAsync(
        int[] stationIds,
        int[] lineIds)
    {
        var assignments = await _fixture.Context.StationLines
            .Where(sl =>
                stationIds.Contains(sl.StationId) ||
                lineIds.Contains(sl.MetroLineId))
            .ToListAsync();

        _fixture.Context.StationLines.RemoveRange(assignments);
        await _fixture.Context.SaveChangesAsync();

        var stations = await _fixture.Context.Stations
            .Where(s => stationIds.Contains(s.Id))
            .ToListAsync();

        _fixture.Context.Stations.RemoveRange(stations);

        var lines = await _fixture.Context.MetroLines
            .Where(l => lineIds.Contains(l.Id))
            .ToListAsync();

        _fixture.Context.MetroLines.RemoveRange(lines);

        await _fixture.Context.SaveChangesAsync();
    }
}
