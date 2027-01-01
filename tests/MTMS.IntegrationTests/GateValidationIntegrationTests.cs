
using Microsoft.EntityFrameworkCore;
using MTMS.Domain.Entities;
using MTMS.Infrastructure.Services;
using MTMS.IntegrationTests.Fixtures;
using Xunit;

namespace MTMS.IntegrationTests;

public class GateValidationIntegrationTests
    : IClassFixture<SqlServerFixture>
{
    private readonly SqlServerFixture _fixture;

    public GateValidationIntegrationTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
    }

    private sealed record TestData(
        Station GateStation,
        Station OtherStation,
        TokenTransaction? Token,
        string TokenNumber);

    private async Task<TestData> CreateTestDataAsync(
        bool createToken = true,
        string status = "Issued",
        DateTime? journeyDate = null,
        bool activeStation = true)
    {
        var gateStation = new Station
        {
            StationCode = $"G{Guid.NewGuid():N}"[..8],
            StationName = $"Gate_{Guid.NewGuid():N}"[..20],
            IsActive = activeStation
        };

        var otherStation = new Station
        {
            StationCode = $"G{Guid.NewGuid():N}"[..8],
            StationName = $"Other_{Guid.NewGuid():N}"[..20],
            IsActive = true
        };

        _fixture.Context.Stations.AddRange(
            gateStation,
            otherStation);

        await _fixture.Context.SaveChangesAsync();

        var tokenNumber = $"GT-{Guid.NewGuid():N}"[..35];

        TokenTransaction? token = null;

        if (createToken)
        {
            token = new TokenTransaction
            {
                TokenNumber = tokenNumber,
                OriginStationId = gateStation.Id,
                OriginStationName = gateStation.StationName,
                DestinationStationId = otherStation.Id,
                DestinationStationName = otherStation.StationName,
                DistanceKm = 5.5m,
                FareAmount = 15m,
                FareProduct = "Standard",
                FarePolicyId = 1,
                PolicyName = "Test Policy",
                FareSlabId = 1,
                JourneyDate = journeyDate ?? DateTime.Today,
                IssuedAt = DateTime.Now,
                PaymentMethod = "Cash",
                Status = status
            };

            _fixture.Context.TokenTransactions.Add(token);
            await _fixture.Context.SaveChangesAsync();
        }

        return new TestData(
            gateStation,
            otherStation,
            token,
            tokenNumber);
    }

    private async Task CleanupAsync(TestData data)
    {
        var logs = await _fixture.Context.GateValidationLogs
            .Where(l =>
                l.TokenNumber == data.TokenNumber ||
                l.GateStationId == data.GateStation.Id ||
                l.GateStationId == data.OtherStation.Id)
            .ToListAsync();

        _fixture.Context.GateValidationLogs.RemoveRange(logs);

        if (data.Token != null)
        {
            var token = await _fixture.Context.TokenTransactions
                .FirstOrDefaultAsync(t => t.Id == data.Token.Id);

            if (token != null)
                _fixture.Context.TokenTransactions.Remove(token);
        }

        var stations = await _fixture.Context.Stations
            .Where(s =>
                s.Id == data.GateStation.Id ||
                s.Id == data.OtherStation.Id)
            .ToListAsync();

        _fixture.Context.Stations.RemoveRange(stations);

        await _fixture.Context.SaveChangesAsync();
    }

    private GateValidationService CreateService()
    {
        return new GateValidationService(_fixture.Context);
    }

    // 1
    [Fact]
    public async Task ValidateAndUseTokenAsync_ValidToken_ReturnsTrue()
    {
        var data = await CreateTestDataAsync();

        try
        {
            var result = await CreateService()
                .ValidateAndUseTokenAsync(
                    data.TokenNumber,
                    data.GateStation.Id);

            Assert.True(result);

            var savedToken = await _fixture.Context.TokenTransactions
                .AsNoTracking()
                .FirstAsync(t => t.Id == data.Token!.Id);

            Assert.Equal("Used", savedToken.Status);
            Assert.NotNull(savedToken.UsedAt);
        }
        finally
        {
            await CleanupAsync(data);
        }
    }

    // 2
    [Fact]
    public async Task ValidateAndUseTokenAsync_ValidToken_CreatesSuccessfulAuditLog()
    {
        var data = await CreateTestDataAsync();

        try
        {
            await CreateService().ValidateAndUseTokenAsync(
                data.TokenNumber,
                data.GateStation.Id);

            var log = await _fixture.Context.GateValidationLogs
                .AsNoTracking()
                .FirstOrDefaultAsync(l =>
                    l.TokenNumber == data.TokenNumber);

            Assert.NotNull(log);
            Assert.True(log.IsSuccessful);
            Assert.Equal(data.GateStation.Id, log.GateStationId);
            Assert.Equal(
                data.GateStation.StationName,
                log.GateStationName);
            Assert.Contains("accepted", log.ResultMessage);
        }
        finally
        {
            await CleanupAsync(data);
        }
    }

    // 3
    [Fact]
    public async Task ValidateAndUseTokenAsync_SecondUse_ReturnsFalse()
    {
        var data = await CreateTestDataAsync();

        try
        {
            var service = CreateService();

            var firstResult = await service.ValidateAndUseTokenAsync(
                data.TokenNumber,
                data.GateStation.Id);

            var secondResult = await service.ValidateAndUseTokenAsync(
                data.TokenNumber,
                data.GateStation.Id);

            Assert.True(firstResult);
            Assert.False(secondResult);

            var logs = await _fixture.Context.GateValidationLogs
                .AsNoTracking()
                .Where(l => l.TokenNumber == data.TokenNumber)
                .ToListAsync();

            Assert.Equal(2, logs.Count);
            Assert.Single(logs.Where(l => l.IsSuccessful));
            Assert.Single(logs.Where(l => !l.IsSuccessful));
        }
        finally
        {
            await CleanupAsync(data);
        }
    }

    // 4
    [Fact]
    public async Task ValidateAndUseTokenAsync_WrongGateStation_ReturnsFalse()
    {
        var data = await CreateTestDataAsync();

        try
        {
            var result = await CreateService()
                .ValidateAndUseTokenAsync(
                    data.TokenNumber,
                    data.OtherStation.Id);

            Assert.False(result);

            var token = await _fixture.Context.TokenTransactions
                .AsNoTracking()
                .FirstAsync(t => t.Id == data.Token!.Id);

            Assert.Equal("Issued", token.Status);
        }
        finally
        {
            await CleanupAsync(data);
        }
    }

    // 5
    [Fact]
    public async Task ValidateAndUseTokenAsync_WrongStation_CreatesFailedAuditLog()
    {
        var data = await CreateTestDataAsync();

        try
        {
            await CreateService().ValidateAndUseTokenAsync(
                data.TokenNumber,
                data.OtherStation.Id);

            var log = await _fixture.Context.GateValidationLogs
                .AsNoTracking()
                .FirstOrDefaultAsync(l =>
                    l.TokenNumber == data.TokenNumber);

            Assert.NotNull(log);
            Assert.False(log.IsSuccessful);
            Assert.Equal(data.OtherStation.Id, log.GateStationId);
            Assert.Contains("Invalid", log.ResultMessage);
        }
        finally
        {
            await CleanupAsync(data);
        }
    }

    // 6
    [Fact]
    public async Task ValidateAndUseTokenAsync_ExpiredToken_ReturnsFalse()
    {
        var data = await CreateTestDataAsync(
            journeyDate: DateTime.Today.AddDays(-1));

        try
        {
            var result = await CreateService()
                .ValidateAndUseTokenAsync(
                    data.TokenNumber,
                    data.GateStation.Id);

            Assert.False(result);

            var token = await _fixture.Context.TokenTransactions
                .AsNoTracking()
                .FirstAsync(t => t.Id == data.Token!.Id);

            Assert.Equal("Issued", token.Status);
        }
        finally
        {
            await CleanupAsync(data);
        }
    }

    // 7
    [Fact]
    public async Task ValidateAndUseTokenAsync_AlreadyUsedToken_ReturnsFalse()
    {
        var data = await CreateTestDataAsync(status: "Used");

        try
        {
            var result = await CreateService()
                .ValidateAndUseTokenAsync(
                    data.TokenNumber,
                    data.GateStation.Id);

            Assert.False(result);
        }
        finally
        {
            await CleanupAsync(data);
        }
    }

    // 8
    [Fact]
    public async Task ValidateAndUseTokenAsync_NonexistentToken_ReturnsFalse()
    {
        var data = await CreateTestDataAsync(createToken: false);

        try
        {
            var result = await CreateService()
                .ValidateAndUseTokenAsync(
                    data.TokenNumber,
                    data.GateStation.Id);

            Assert.False(result);
        }
        finally
        {
            await CleanupAsync(data);
        }
    }

    // 9
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task ValidateAndUseTokenAsync_EmptyToken_ReturnsFalse(
        string tokenNumber)
    {
        var data = await CreateTestDataAsync(createToken: false);

        try
        {
            var result = await CreateService()
                .ValidateAndUseTokenAsync(
                    tokenNumber,
                    data.GateStation.Id);

            Assert.False(result);

            var log = await _fixture.Context.GateValidationLogs
                .AsNoTracking()
                .FirstOrDefaultAsync(l =>
                    l.GateStationId == data.GateStation.Id);

            Assert.NotNull(log);
            Assert.False(log.IsSuccessful);
            Assert.Equal("Token number is required.", log.ResultMessage);
        }
        finally
        {
            await CleanupAsync(data);
        }
    }

    // 10
    [Fact]
    public async Task ValidateAndUseTokenAsync_InactiveGateStation_ReturnsFalse()
    {
        var data = await CreateTestDataAsync(activeStation: false);

        try
        {
            var result = await CreateService()
                .ValidateAndUseTokenAsync(
                    data.TokenNumber,
                    data.GateStation.Id);

            Assert.False(result);

            var log = await _fixture.Context.GateValidationLogs
                .AsNoTracking()
                .FirstOrDefaultAsync(l =>
                    l.TokenNumber == data.TokenNumber);

            Assert.NotNull(log);
            Assert.False(log.IsSuccessful);
            Assert.Equal("Unknown", log.GateStationName);
        }
        finally
        {
            await CleanupAsync(data);
        }
    }

    // 11
    [Fact]
    public async Task ValidateAndUseTokenAsync_NonexistentGateStation_ReturnsFalse()
    {
        var data = await CreateTestDataAsync();

        try
        {
            var invalidStationId = int.MaxValue;

            var result = await CreateService()
                .ValidateAndUseTokenAsync(
                    data.TokenNumber,
                    invalidStationId);

            Assert.False(result);

            var log = await _fixture.Context.GateValidationLogs
                .AsNoTracking()
                .FirstOrDefaultAsync(l =>
                    l.TokenNumber == data.TokenNumber);

            Assert.NotNull(log);
            Assert.False(log.IsSuccessful);
            Assert.Equal("Unknown", log.GateStationName);
        }
        finally
        {
            await CleanupAsync(data);
        }
    }

    // 12
    [Fact]
    public async Task ValidateAndUseTokenAsync_TrimsTokenNumber_ReturnsTrue()
    {
        var data = await CreateTestDataAsync();

        try
        {
            var result = await CreateService()
                .ValidateAndUseTokenAsync(
                    $"  {data.TokenNumber}  ",
                    data.GateStation.Id);

            Assert.True(result);

            var token = await _fixture.Context.TokenTransactions
                .AsNoTracking()
                .FirstAsync(t => t.Id == data.Token!.Id);

            Assert.Equal("Used", token.Status);
        }
        finally
        {
            await CleanupAsync(data);
        }
    }

    // 13
    [Fact]
    public async Task ValidateAndUseTokenAsync_ConcurrentRequests_OnlyOneSucceeds()
    {
        var data = await CreateTestDataAsync();

        try
        {
            await using var context1 = _fixture.CreateNewContext();
            await using var context2 = _fixture.CreateNewContext();

            var service1 = new GateValidationService(context1);
            var service2 = new GateValidationService(context2);

            var task1 = service1.ValidateAndUseTokenAsync(
                data.TokenNumber,
                data.GateStation.Id);

            var task2 = service2.ValidateAndUseTokenAsync(
                data.TokenNumber,
                data.GateStation.Id);

            var results = await Task.WhenAll(task1, task2);

            Assert.Equal(1, results.Count(result => result));

            var savedToken = await _fixture.Context.TokenTransactions
                .AsNoTracking()
                .FirstAsync(t => t.Id == data.Token!.Id);

            Assert.Equal("Used", savedToken.Status);
            Assert.NotNull(savedToken.UsedAt);

            var logs = await _fixture.Context.GateValidationLogs
                .AsNoTracking()
                .Where(l => l.TokenNumber == data.TokenNumber)
                .ToListAsync();

            Assert.Equal(2, logs.Count);
            Assert.Single(logs.Where(l => l.IsSuccessful));
            Assert.Single(logs.Where(l => !l.IsSuccessful));
        }
        finally
        {
            await CleanupAsync(data);
        }
    }

    // 14
    [Fact]
    public async Task ValidateAndUseTokenAsync_OverlengthToken_ReturnsFalse()
    {
        var data = await CreateTestDataAsync(createToken: false);

        try
        {
            var longTokenNumber = new string('A', 51);

            var result = await CreateService()
                .ValidateAndUseTokenAsync(
                    longTokenNumber,
                    data.GateStation.Id);

            Assert.False(result);

            var log = await _fixture.Context.GateValidationLogs
                .AsNoTracking()
                .FirstOrDefaultAsync(l =>
                    l.GateStationId == data.GateStation.Id);

            Assert.NotNull(log);
            Assert.False(log.IsSuccessful);
            Assert.Equal("Invalid token number.", log.ResultMessage);
        }
        finally
        {
            await CleanupAsync(data);
        }
    }

    // 15
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task ValidateAndUseTokenAsync_InvalidGateStationId_ReturnsFalse(
        int gateStationId)
    {
        var data = await CreateTestDataAsync();

        try
        {
            var result = await CreateService()
                .ValidateAndUseTokenAsync(
                    data.TokenNumber,
                    gateStationId);

            Assert.False(result);

            var log = await _fixture.Context.GateValidationLogs
                .AsNoTracking()
                .FirstOrDefaultAsync(l =>
                    l.TokenNumber == data.TokenNumber);

            Assert.NotNull(log);
            Assert.False(log.IsSuccessful);
            Assert.Equal("Unknown", log.GateStationName);
        }
        finally
        {
            await CleanupAsync(data);
        }
    }

    // 16
    [Fact]
    public async Task ValidateAndUseTokenAsync_CancelledRequest_ThrowsOperationCanceledException()
    {
        var data = await CreateTestDataAsync();

        try
        {
            using var cancellationTokenSource =
                new CancellationTokenSource();

            await cancellationTokenSource.CancelAsync();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                async () =>
                    await CreateService().ValidateAndUseTokenAsync(
                        data.TokenNumber,
                        data.GateStation.Id,
                        cancellationTokenSource.Token));
        }
        finally
        {
            await CleanupAsync(data);
        }
    }
}
