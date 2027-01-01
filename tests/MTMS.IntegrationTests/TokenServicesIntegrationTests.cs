
using Microsoft.EntityFrameworkCore;
using MTMS.Domain.Entities;
using MTMS.Infrastructure.Services;
using MTMS.IntegrationTests.Fixtures;
using Xunit;

namespace MTMS.IntegrationTests;

public class TokenServicesIntegrationTests
    : IClassFixture<SqlServerFixture>
{
    private const string TestFareProduct = "Airport Express";

    private readonly SqlServerFixture _fixture;

    public TokenServicesIntegrationTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
    }

    private sealed record TestData(
        Station From,
        Station To,
        StationRoute? Route,
        FarePolicy? Policy,
        FareSlab? Slab);

    private async Task<TestData> CreateTestDataAsync(
        bool createRoute = true,
        bool createPolicy = true,
        bool createSlab = true)
    {
        var from = new Station
        {
            StationCode = $"S{Guid.NewGuid():N}"[..8],
            StationName = $"Origin_{Guid.NewGuid():N}"[..20],
            IsActive = true
        };

        var to = new Station
        {
            StationCode = $"S{Guid.NewGuid():N}"[..8],
            StationName = $"Destination_{Guid.NewGuid():N}"[..20],
            IsActive = true
        };

        _fixture.Context.Stations.AddRange(from, to);
        await _fixture.Context.SaveChangesAsync();

        StationRoute? route = null;
        FarePolicy? policy = null;
        FareSlab? slab = null;

        if (createRoute)
        {
            route = new StationRoute
            {
                FromStationId = from.Id,
                ToStationId = to.Id,
                DistanceKm = 5.5m,
                IsActive = true
            };

            _fixture.Context.StationRoutes.Add(route);
        }

        if (createPolicy)
        {
            policy = new FarePolicy
            {
                PolicyName = $"TokenPolicy_{Guid.NewGuid():N}"[..30],
                FareProduct = TestFareProduct,
                EffectiveFrom = DateTime.Today,
                EffectiveTo = null,
                IsActive = true
            };

            _fixture.Context.FarePolicies.Add(policy);
            await _fixture.Context.SaveChangesAsync();

            if (createSlab)
            {
                slab = new FareSlab
                {
                    FarePolicyId = policy.Id,
                    MinimumDistanceKm = 0,
                    MaximumDistanceKm = null,
                    WeekdayFare = 15m,
                    SundayHolidayFare = 15m
                };

                _fixture.Context.FareSlabs.Add(slab);
            }
        }

        await _fixture.Context.SaveChangesAsync();

        return new TestData(from, to, route, policy, slab);
    }

    private async Task CleanupAsync(TestData data)
    {
        var tokens = await _fixture.Context.TokenTransactions
            .Where(t =>
                t.OriginStationId == data.From.Id ||
                t.DestinationStationId == data.From.Id ||
                t.OriginStationId == data.To.Id ||
                t.DestinationStationId == data.To.Id)
            .ToListAsync();

        _fixture.Context.TokenTransactions.RemoveRange(tokens);

        var routes = await _fixture.Context.StationRoutes
            .Where(r =>
                r.FromStationId == data.From.Id ||
                r.ToStationId == data.From.Id ||
                r.FromStationId == data.To.Id ||
                r.ToStationId == data.To.Id)
            .ToListAsync();

        _fixture.Context.StationRoutes.RemoveRange(routes);

        if (data.Policy != null)
        {
            var slabs = await _fixture.Context.FareSlabs
                .Where(s => s.FarePolicyId == data.Policy.Id)
                .ToListAsync();

            _fixture.Context.FareSlabs.RemoveRange(slabs);

            var policy = await _fixture.Context.FarePolicies
                .FindAsync(data.Policy.Id);

            if (policy != null)
                _fixture.Context.FarePolicies.Remove(policy);
        }

        var from = await _fixture.Context.Stations
            .FindAsync(data.From.Id);

        var to = await _fixture.Context.Stations
            .FindAsync(data.To.Id);

        if (from != null)
            _fixture.Context.Stations.Remove(from);

        if (to != null)
            _fixture.Context.Stations.Remove(to);

        await _fixture.Context.SaveChangesAsync();
    }

    private TokenIssuanceService CreateIssuanceService()
    {
        var routeService =
            new RouteCalculationService(_fixture.Context);

        var fareService =
            new FareCalculationService(_fixture.Context, routeService);

        return new TokenIssuanceService(
            _fixture.Context,
            fareService);
    }

    private TokenManagementService CreateManagementService()
    {
        return new TokenManagementService(_fixture.Context);
    }

    private Task<TokenTransaction?> IssueTestTokenAsync(
        TestData data,
        DateTime? journeyDate = null,
        string fareProduct = TestFareProduct)
    {
        return CreateIssuanceService().IssueTokenAsync(
            data.From.Id,
            data.To.Id,
            journeyDate ?? DateTime.Today,
            fareProduct);
    }

    // 1
    [Fact]
    public async Task IssueTokenAsync_ValidJourney_SavesTokenToSqlServer()
    {
        var data = await CreateTestDataAsync();

        try
        {
            var token = await IssueTestTokenAsync(data);

            Assert.NotNull(token);
            Assert.True(token.Id > 0);
            Assert.StartsWith("MTM-", token.TokenNumber);
            Assert.Equal(data.From.Id, token.OriginStationId);
            Assert.Equal(data.To.Id, token.DestinationStationId);
            Assert.Equal(5.5m, token.DistanceKm);
            Assert.Equal(15m, token.FareAmount);
            Assert.Equal(TestFareProduct, token.FareProduct);
            Assert.Equal(data.Policy!.Id, token.FarePolicyId);
            Assert.Equal(data.Slab!.Id, token.FareSlabId);
            Assert.Equal("Cash", token.PaymentMethod);
            Assert.Equal("Issued", token.Status);
            Assert.Equal(DateTime.Today, token.JourneyDate);

            var saved = await _fixture.Context.TokenTransactions
                .FirstOrDefaultAsync(t => t.Id == token.Id);

            Assert.NotNull(saved);
            Assert.Equal(token.TokenNumber, saved.TokenNumber);
        }
        finally
        {
            await CleanupAsync(data);
        }
    }

    // 2
    [Fact]
    public async Task IssueTokenAsync_MultipleTokens_GeneratesUniqueTokenNumbers()
    {
        var data = await CreateTestDataAsync();

        try
        {
            var first = await IssueTestTokenAsync(data);
            var second = await IssueTestTokenAsync(data);

            Assert.NotNull(first);
            Assert.NotNull(second);
            Assert.NotEqual(first.TokenNumber, second.TokenNumber);
        }
        finally
        {
            await CleanupAsync(data);
        }
    }

    // 3
    [Fact]
    public async Task IssueTokenAsync_YesterdayJourney_ReturnsNull()
    {
        var data = await CreateTestDataAsync();

        try
        {
            var result = await IssueTestTokenAsync(
                data,
                DateTime.Today.AddDays(-1));

            Assert.Null(result);
        }
        finally
        {
            await CleanupAsync(data);
        }
    }

    // 4
    [Fact]
    public async Task IssueTokenAsync_FutureJourney_ReturnsNull()
    {
        var data = await CreateTestDataAsync();

        try
        {
            var result = await IssueTestTokenAsync(
                data,
                DateTime.Today.AddDays(1));

            Assert.Null(result);
        }
        finally
        {
            await CleanupAsync(data);
        }
    }

    // 5
    [Fact]
    public async Task IssueTokenAsync_InvalidOriginId_ReturnsNull()
    {
        var data = await CreateTestDataAsync();

        try
        {
            var result = await CreateIssuanceService().IssueTokenAsync(
                0,
                data.To.Id,
                DateTime.Today,
                TestFareProduct);

            Assert.Null(result);
        }
        finally
        {
            await CleanupAsync(data);
        }
    }

    // 6
    [Fact]
    public async Task IssueTokenAsync_InvalidDestinationId_ReturnsNull()
    {
        var data = await CreateTestDataAsync();

        try
        {
            var result = await CreateIssuanceService().IssueTokenAsync(
                data.From.Id,
                0,
                DateTime.Today,
                TestFareProduct);

            Assert.Null(result);
        }
        finally
        {
            await CleanupAsync(data);
        }
    }

    // 7
    [Fact]
    public async Task IssueTokenAsync_SameStations_ReturnsNull()
    {
        var data = await CreateTestDataAsync();

        try
        {
            var result = await CreateIssuanceService().IssueTokenAsync(
                data.From.Id,
                data.From.Id,
                DateTime.Today,
                TestFareProduct);

            Assert.Null(result);
        }
        finally
        {
            await CleanupAsync(data);
        }
    }

    // 8
    [Fact]
    public async Task IssueTokenAsync_UnsupportedFareProduct_ReturnsNull()
    {
        var data = await CreateTestDataAsync();

        try
        {
            var result = await CreateIssuanceService().IssueTokenAsync(
                data.From.Id,
                data.To.Id,
                DateTime.Today,
                "InvalidProduct");

            Assert.Null(result);
        }
        finally
        {
            await CleanupAsync(data);
        }
    }

    // 9
    [Fact]
    public async Task IssueTokenAsync_UnavailableRoute_ReturnsNull()
    {
        var data = await CreateTestDataAsync(createRoute: false);

        try
        {
            var result = await IssueTestTokenAsync(data);

            Assert.Null(result);
        }
        finally
        {
            await CleanupAsync(data);
        }
    }

    // 10
    [Fact]
    public async Task IssueTokenAsync_MissingFarePolicy_ReturnsNull()
    {
        var data = await CreateTestDataAsync(createPolicy: false);

        try
        {
            var result = await IssueTestTokenAsync(data);

            Assert.Null(result);
        }
        finally
        {
            await CleanupAsync(data);
        }
    }

    // 11
    [Fact]
    public async Task IssueTokenAsync_IncompleteFareSlabs_ReturnsNull()
    {
        var data = await CreateTestDataAsync(createSlab: false);

        try
        {
            var result = await IssueTestTokenAsync(data);

            Assert.Null(result);
        }
        finally
        {
            await CleanupAsync(data);
        }
    }

    // 12
    [Fact]
    public async Task GetAllTokensAsync_ReturnsTokensInDescendingIssueOrder()
    {
        var data = await CreateTestDataAsync();

        try
        {
            var first = await IssueTestTokenAsync(data);
            var second = await IssueTestTokenAsync(data);

            Assert.NotNull(first);
            Assert.NotNull(second);

            second.IssuedAt = first.IssuedAt.AddMinutes(1);
            await _fixture.Context.SaveChangesAsync();

            var result = await CreateManagementService()
                .GetAllTokensAsync();

            var firstIndex = result.FindIndex(t => t.Id == first.Id);
            var secondIndex = result.FindIndex(t => t.Id == second.Id);

            Assert.True(firstIndex >= 0);
            Assert.True(secondIndex >= 0);
            Assert.True(secondIndex < firstIndex);
        }
        finally
        {
            await CleanupAsync(data);
        }
    }

    // 13
    [Fact]
    public async Task GetTokenByNumberAsync_ReturnsCorrectToken()
    {
        var data = await CreateTestDataAsync();

        try
        {
            var issued = await IssueTestTokenAsync(data);

            Assert.NotNull(issued);

            var result = await CreateManagementService()
                .GetTokenByNumberAsync(issued.TokenNumber);

            Assert.NotNull(result);
            Assert.Equal(issued.Id, result.Id);
            Assert.Equal(issued.TokenNumber, result.TokenNumber);
        }
        finally
        {
            await CleanupAsync(data);
        }
    }

    // 14
    [Fact]
    public async Task GetTokenByNumberAsync_TrimsTokenNumber()
    {
        var data = await CreateTestDataAsync();

        try
        {
            var issued = await IssueTestTokenAsync(data);

            Assert.NotNull(issued);

            var result = await CreateManagementService()
                .GetTokenByNumberAsync($"  {issued.TokenNumber}  ");

            Assert.NotNull(result);
            Assert.Equal(issued.Id, result.Id);
        }
        finally
        {
            await CleanupAsync(data);
        }
    }

    // 15
    [Fact]
    public async Task GetTokenByNumberAsync_MissingToken_ReturnsNull()
    {
        var result = await CreateManagementService()
            .GetTokenByNumberAsync("NON_EXISTENT_TOKEN");

        Assert.Null(result);
    }

    // 16
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task GetTokenByNumberAsync_EmptyNumber_ReturnsNull(
        string tokenNumber)
    {
        var result = await CreateManagementService()
            .GetTokenByNumberAsync(tokenNumber);

        Assert.Null(result);
    }

    // 17
    [Fact]
    public async Task SearchTokensAsync_ByTokenNumber_ReturnsMatchingToken()
    {
        var data = await CreateTestDataAsync();

        try
        {
            var issued = await IssueTestTokenAsync(data);

            Assert.NotNull(issued);

            var result = await CreateManagementService()
                .SearchTokensAsync(issued.TokenNumber);

            Assert.Contains(result, t => t.Id == issued.Id);
        }
        finally
        {
            await CleanupAsync(data);
        }
    }

    // 18
    [Fact]
    public async Task SearchTokensAsync_ByOriginStation_ReturnsMatchingToken()
    {
        var data = await CreateTestDataAsync();

        try
        {
            var issued = await IssueTestTokenAsync(data);

            Assert.NotNull(issued);

            var result = await CreateManagementService()
                .SearchTokensAsync(data.From.StationName);

            Assert.Contains(result, t => t.Id == issued.Id);
        }
        finally
        {
            await CleanupAsync(data);
        }
    }

    // 19
    [Fact]
    public async Task SearchTokensAsync_ByDestinationStation_ReturnsMatchingToken()
    {
        var data = await CreateTestDataAsync();

        try
        {
            var issued = await IssueTestTokenAsync(data);

            Assert.NotNull(issued);

            var result = await CreateManagementService()
                .SearchTokensAsync(data.To.StationName);

            Assert.Contains(result, t => t.Id == issued.Id);
        }
        finally
        {
            await CleanupAsync(data);
        }
    }

    // 20
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task SearchTokensAsync_EmptySearch_ReturnsAllTokens(
        string searchTerm)
    {
        var data = await CreateTestDataAsync();

        try
        {
            var issued = await IssueTestTokenAsync(data);

            Assert.NotNull(issued);

            var result = await CreateManagementService()
                .SearchTokensAsync(searchTerm);

            Assert.Contains(result, t => t.Id == issued.Id);
        }
        finally
        {
            await CleanupAsync(data);
        }
    }

    // 21
    [Fact]
    public async Task SearchTokensAsync_NoMatch_ReturnsEmptyList()
    {
        var result = await CreateManagementService()
            .SearchTokensAsync("NO_MATCH_123456789");

        Assert.Empty(result);
    }

    // 22
    [Fact]
    public async Task SearchTokensAsync_RespectsPagination()
    {
        var data = await CreateTestDataAsync();

        try
        {
            var first = await IssueTestTokenAsync(data);
            var second = await IssueTestTokenAsync(data);
            var third = await IssueTestTokenAsync(data);

            Assert.NotNull(first);
            Assert.NotNull(second);
            Assert.NotNull(third);

            var service = CreateManagementService();

            var page1 = await service.SearchTokensAsync(
                data.From.StationName,
                page: 1,
                pageSize: 2);

            var page2 = await service.SearchTokensAsync(
                data.From.StationName,
                page: 2,
                pageSize: 2);

            Assert.Equal(2, page1.Count);
            Assert.Single(page2);

            Assert.Empty(
                page1.Select(t => t.Id)
                    .Intersect(page2.Select(t => t.Id)));

            Assert.Contains(page1, t => t.Id == first.Id ||
                                         t.Id == second.Id ||
                                         t.Id == third.Id);

            Assert.Contains(page2, t => t.Id == first.Id ||
                                         t.Id == second.Id ||
                                         t.Id == third.Id);
        }
        finally
        {
            await CleanupAsync(data);
        }
    }
}
