
using Microsoft.EntityFrameworkCore;
using MTMS.Domain.Entities;
using MTMS.Infrastructure.Services;
using MTMS.IntegrationTests.Fixtures;

namespace MTMS.IntegrationTests;

public class MetroLineIntegrationTests :
    IClassFixture<SqlServerFixture>
{
    private readonly SqlServerFixture _fixture;

    public MetroLineIntegrationTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task AddLineAsync_SavesMetroLineToSqlServer()
    {
        // Arrange
        var lineCode = $"T{Guid.NewGuid():N}"[..8].ToUpperInvariant();

        var metroLine = new MetroLine
        {
            LineCode = lineCode,
            LineName = "Integration Test Metro Line",
            IsActive = true
        };

        var service = new MetroLineService(_fixture.Context);

        try
        {
            // Act
            await service.AddLineAsync(metroLine);

            // Assert
            var savedLine = await _fixture.Context.MetroLines
                .AsNoTracking()
                .FirstOrDefaultAsync(l => l.LineCode == lineCode);

            Assert.NotNull(savedLine);
            Assert.Equal(lineCode, savedLine.LineCode);
            Assert.Equal(
                "Integration Test Metro Line",
                savedLine.LineName);
            Assert.True(savedLine.IsActive);
        }
        finally
        {
            // Cleanup
            var lineToDelete = await _fixture.Context.MetroLines
                .FirstOrDefaultAsync(l => l.LineCode == lineCode);

            if (lineToDelete != null)
            {
                _fixture.Context.MetroLines.Remove(lineToDelete);
                await _fixture.Context.SaveChangesAsync();
            }
        }
    }

    [Fact]
    public async Task GetLineByIdAsync_ReturnsCorrectMetroLine()
    {
        // Arrange
        var lineCode = $"T{Guid.NewGuid():N}"[..8].ToUpperInvariant();

        var metroLine = new MetroLine
        {
            LineCode = lineCode,
            LineName = "Retrieve Test Metro Line",
            IsActive = true
        };

        await _fixture.Context.MetroLines.AddAsync(metroLine);
        await _fixture.Context.SaveChangesAsync();

        var service = new MetroLineService(_fixture.Context);

        try
        {
            // Act
            var result = await service.GetLineByIdAsync(metroLine.Id);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(metroLine.Id, result.Id);
            Assert.Equal(lineCode, result.LineCode);
            Assert.Equal("Retrieve Test Metro Line", result.LineName);
        }
        finally
        {
            // Cleanup
            _fixture.Context.MetroLines.Remove(metroLine);
            await _fixture.Context.SaveChangesAsync();
        }
    }

    [Fact]
    public async Task UpdateLineAsync_UpdatesMetroLineInSqlServer()
    {
        // Arrange
        var lineCode = $"T{Guid.NewGuid():N}"[..8].ToUpperInvariant();

        var metroLine = new MetroLine
        {
            LineCode = lineCode,
            LineName = "Original Metro Line Name",
            IsActive = true
        };

        await _fixture.Context.MetroLines.AddAsync(metroLine);
        await _fixture.Context.SaveChangesAsync();

        var service = new MetroLineService(_fixture.Context);

        try
        {
            // Act
            metroLine.LineName = "Updated Metro Line Name";

            await service.UpdateLineAsync(metroLine);

            // Assert
            var updatedLine = await _fixture.Context.MetroLines
                .AsNoTracking()
                .FirstAsync(l => l.Id == metroLine.Id);

            Assert.Equal("Updated Metro Line Name", updatedLine.LineName);
            Assert.Equal(lineCode, updatedLine.LineCode);
        }
        finally
        {
            // Cleanup
            _fixture.Context.MetroLines.Remove(metroLine);
            await _fixture.Context.SaveChangesAsync();
        }
    }

    [Fact]
    public async Task DeactivateLineAsync_SetsMetroLineInactive()
    {
        // Arrange
        var lineCode = $"T{Guid.NewGuid():N}"[..8].ToUpperInvariant();

        var metroLine = new MetroLine
        {
            LineCode = lineCode,
            LineName = "Metro Line To Deactivate",
            IsActive = true
        };

        await _fixture.Context.MetroLines.AddAsync(metroLine);
        await _fixture.Context.SaveChangesAsync();

        var service = new MetroLineService(_fixture.Context);

        try
        {
            // Act
            await service.DeactivateLineAsync(metroLine.Id);

            // Assert
            var deactivatedLine = await _fixture.Context.MetroLines
                .AsNoTracking()
                .FirstAsync(l => l.Id == metroLine.Id);

            Assert.False(deactivatedLine.IsActive);
        }
        finally
        {
            // Cleanup
            _fixture.Context.MetroLines.Remove(metroLine);
            await _fixture.Context.SaveChangesAsync();
        }
    }


    [Fact]
    public async Task SearchLinesAsync_ReturnsMatchingMetroLines()
    {
        // Arrange
        var lineCode = $"T{Guid.NewGuid():N}"[..8].ToUpperInvariant();

        var metroLine = new MetroLine
        {
            LineCode = lineCode,
            LineName = "Integration Search Metro Line",
            IsActive = true
        };

        await _fixture.Context.MetroLines.AddAsync(metroLine);
        await _fixture.Context.SaveChangesAsync();

        var service = new MetroLineService(_fixture.Context);

        try
        {
            // Act
            var results = await service.SearchLinesAsync(
                "Integration Search");

            // Assert
            Assert.Contains(results, l => l.Id == metroLine.Id);
        }
        finally
        {
            // Cleanup
            _fixture.Context.MetroLines.Remove(metroLine);
            await _fixture.Context.SaveChangesAsync();
        }
    }
    [Fact]
    public async Task GetAllLinesAsync_ReturnsAllMetroLines()
    {
        // Arrange
        var lineCode = $"T{Guid.NewGuid():N}"[..8].ToUpperInvariant();

        var metroLine = new MetroLine
        {
            LineCode = lineCode,
            LineName = "Integration Get All Metro Line",
            IsActive = true
        };

        await _fixture.Context.MetroLines.AddAsync(metroLine);
        await _fixture.Context.SaveChangesAsync();

        var service = new MetroLineService(_fixture.Context);

        try
        {
            // Act
            var results = await service.GetAllLinesAsync();

            // Assert
            Assert.Contains(results, l => l.Id == metroLine.Id);
        }
        finally
        {
            // Cleanup
            _fixture.Context.MetroLines.Remove(metroLine);
            await _fixture.Context.SaveChangesAsync();
        }
    }
}
