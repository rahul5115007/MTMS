
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MTMS.Domain.Entities;
using MTMS.Infrastructure.Data;
using MTMS.Infrastructure.Services;
using Xunit;

namespace MTMS.UnitTests.Services;

public class GateValidationServiceTests
{
    private async Task<(
        SqliteConnection Connection,
        MTMSDbContext Context,
        GateValidationService Service)> CreateEnvironmentAsync(
            string status = "Issued")
    {
        var connection = new SqliteConnection(
            "Data Source=:memory:");

        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<MTMSDbContext>()
            .UseSqlite(connection)
            .Options;

        var context = new MTMSDbContext(options);

        await context.Database.EnsureCreatedAsync();


        context.Stations.Add(new Station
        {
            Id = 1,
            StationCode = "STA",
            StationName = "Station A",
            IsActive = true
        });


        context.TokenTransactions.Add(new TokenTransaction
        {
            TokenNumber = "MTM-TEST-001",
            OriginStationId = 1,
            OriginStationName = "Station A",
            DestinationStationId = 2,
            DestinationStationName = "Station B",
            DistanceKm = 2.00m,
            FareAmount = 11.00m,
            FareProduct = "Standard",
            FarePolicyId = 1,
            PolicyName = "Test Policy",
            FareSlabId = 1,
            JourneyDate = DateTime.Today,
            IssuedAt = DateTime.Now,
            PaymentMethod = "Cash",
            Status = status
        });

        await context.SaveChangesAsync();

        var service = new GateValidationService(context);

        return (connection, context, service);
    }

    [Fact]
    public async Task ValidateAndUseToken_ValidToken_ReturnsTrue()
    {
        var env = await CreateEnvironmentAsync();

        await using var connection = env.Connection;
        await using var context = env.Context;

        var result = await env.Service.ValidateAndUseTokenAsync(
            "MTM-TEST-001",1);

        var token = await context.TokenTransactions
            .AsNoTracking()
            .FirstAsync();

        Assert.True(result);
        Assert.Equal("Used", token.Status);
        Assert.NotNull(token.UsedAt);
    }

    [Fact]
    public async Task ValidateAndUseToken_AlreadyUsedToken_ReturnsFalse()
    {
        var env = await CreateEnvironmentAsync("Used");

        await using var connection = env.Connection;
        await using var context = env.Context;

        var result = await env.Service.ValidateAndUseTokenAsync(
            "MTM-TEST-001",1);

        Assert.False(result);
    }

    [Fact]
    public async Task ValidateAndUseToken_InvalidToken_ReturnsFalse()
    {
        var env = await CreateEnvironmentAsync();

        await using var connection = env.Connection;
        await using var context = env.Context;

        var result = await env.Service.ValidateAndUseTokenAsync(
            "INVALID-TOKEN",1);

        Assert.False(result);
    }

    [Fact]
    public async Task ValidateAndUseToken_EmptyToken_ReturnsFalse()
    {
        var env = await CreateEnvironmentAsync();

        await using var connection = env.Connection;
        await using var context = env.Context;

        var result = await env.Service.ValidateAndUseTokenAsync(
            " ",1);

        Assert.False(result);
    }

    [Fact]
    public async Task ValidateAndUseToken_SecondAttempt_ReturnsFalse()
    {
        var env = await CreateEnvironmentAsync();

        await using var connection = env.Connection;
        await using var context = env.Context;

        var firstAttempt =
            await env.Service.ValidateAndUseTokenAsync(
                "MTM-TEST-001",1);

        var secondAttempt =
            await env.Service.ValidateAndUseTokenAsync(
                "MTM-TEST-001",1);

        var token = await context.TokenTransactions
            .AsNoTracking()
            .FirstAsync();

        Assert.True(firstAttempt);
        Assert.False(secondAttempt);
        Assert.Equal("Used", token.Status);
        Assert.NotNull(token.UsedAt);
    }


    [Fact]
    public async Task ValidateAndUseToken_ExpiredToken_ReturnsFalse()
    {
        var env = await CreateEnvironmentAsync();

        await using var connection = env.Connection;
        await using var context = env.Context;

        await context.TokenTransactions
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(
                    t => t.JourneyDate,
                    DateTime.Today.AddDays(-1)));

        var result = await env.Service.ValidateAndUseTokenAsync(
            "MTM-TEST-001", 1);

        Assert.False(result);
    }


    [Fact]
    public async Task ValidateAndUseToken_WrongStation_ReturnsFalse()
    {
        var env = await CreateEnvironmentAsync();

        await using var connection = env.Connection;
        await using var context = env.Context;

        var result = await env.Service.ValidateAndUseTokenAsync(
            "MTM-TEST-001", 999);

        Assert.False(result);
    }


}
