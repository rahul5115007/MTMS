
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using MTMS.Domain.Entities;
using MTMS.Infrastructure.Data;
using MTMS.Infrastructure.Identity;
using MTMS.IntegrationTests.Fixtures;

namespace MTMS.IntegrationTests.RouteCalculation;

public class RouteCalculationApiIntegrationTests
    : IClassFixture<MTMSApiTestFixture>
{
    private readonly MTMSApiTestFixture _fixture;

    private const string TestPassword = "Api@Test123!";

    private const string Endpoint =
        "/api/v1/route-calculation/shortest-route";

    public RouteCalculationApiIntegrationTests(
        MTMSApiTestFixture fixture)
    {
        _fixture = fixture;
    }

    // ---------------------------------------------------------
    // SUCCESSFUL ROUTE CALCULATION
    // ---------------------------------------------------------

    [Fact]
    public async Task CalculateShortestRoute_WithConnectedStations_ReturnsOk()
    {
        var stationPair = await CreateStationPairAsync();

        await CreateRouteAsync(
            stationPair.FromStationId,
            stationPair.ToStationId,
            5.5m);

        var token = await CreateUserAndGetAccessTokenAsync("Operator");

        var response = await SendRequestAsync(
            token,
            stationPair.FromStationId,
            stationPair.ToStationId);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var json = await response.Content
            .ReadFromJsonAsync<JsonElement>();

        Assert.Equal(
            stationPair.FromStationId,
            json.GetProperty("originStationId").GetInt32());

        Assert.Equal(
            stationPair.ToStationId,
            json.GetProperty("destinationStationId").GetInt32());

        Assert.Equal(
            5.5m,
            json.GetProperty("totalDistanceKm").GetDecimal());
    }

    [Fact]
    public async Task CalculateShortestRoute_WhenMultiplePathsExist_ReturnsShortestPath()
    {
        var stations = await CreateFourStationsAsync();

        // Path 1: A -> B -> D = 11 km
        await CreateRouteAsync(stations[0], stations[1], 5m);
        await CreateRouteAsync(stations[1], stations[3], 6m);

        // Path 2: A -> C -> D = 5 km
        await CreateRouteAsync(stations[0], stations[2], 2m);
        await CreateRouteAsync(stations[2], stations[3], 3m);

        var token = await CreateUserAndGetAccessTokenAsync("Operator");

        var response = await SendRequestAsync(
            token,
            stations[0],
            stations[3]);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var json = await response.Content
            .ReadFromJsonAsync<JsonElement>();

        Assert.Equal(
            5m,
            json.GetProperty("totalDistanceKm").GetDecimal());

        var stationIds = json.GetProperty("stationIds")
            .EnumerateArray()
            .Select(x => x.GetInt32())
            .ToList();

        Assert.Equal(
            new[] { stations[0], stations[2], stations[3] },
            stationIds);
    }

    // ---------------------------------------------------------
    // INVALID OR UNKNOWN STATIONS
    // ---------------------------------------------------------

    [Fact]
    public async Task CalculateShortestRoute_WithUnknownOrigin_ReturnsNotFound()
    {
        var stationPair = await CreateStationPairAsync();

        var token = await CreateUserAndGetAccessTokenAsync("Operator");

        var response = await SendRequestAsync(
            token,
            999999,
            stationPair.ToStationId);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task CalculateShortestRoute_WithUnknownDestination_ReturnsNotFound()
    {
        var stationPair = await CreateStationPairAsync();

        var token = await CreateUserAndGetAccessTokenAsync("Operator");

        var response = await SendRequestAsync(
            token,
            stationPair.FromStationId,
            999999);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task CalculateShortestRoute_WithDisconnectedStations_ReturnsNotFound()
    {
        var stationPair = await CreateStationPairAsync();

        var token = await CreateUserAndGetAccessTokenAsync("Operator");

        var response = await SendRequestAsync(
            token,
            stationPair.FromStationId,
            stationPair.ToStationId);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task CalculateShortestRoute_WithSameOriginAndDestination_ReturnsBadRequest()
    {
        var stationPair = await CreateStationPairAsync();

        var token = await CreateUserAndGetAccessTokenAsync("Operator");

        var response = await SendRequestAsync(
            token,
            stationPair.FromStationId,
            stationPair.FromStationId);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CalculateShortestRoute_WithZeroOriginId_ReturnsBadRequest()
    {
        var stationPair = await CreateStationPairAsync();

        var token = await CreateUserAndGetAccessTokenAsync("Operator");

        var response = await SendRequestAsync(
            token,
            0,
            stationPair.ToStationId);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CalculateShortestRoute_WithZeroDestinationId_ReturnsBadRequest()
    {
        var stationPair = await CreateStationPairAsync();

        var token = await CreateUserAndGetAccessTokenAsync("Operator");

        var response = await SendRequestAsync(
            token,
            stationPair.FromStationId,
            0);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // ---------------------------------------------------------
    // AUTHORIZATION
    // ---------------------------------------------------------

    [Fact]
    public async Task CalculateShortestRoute_WithoutToken_ReturnsUnauthorized()
    {
        var stationPair = await CreateStationPairAsync();

        var response = await _fixture.Client.PostAsJsonAsync(
            Endpoint,
            new
            {
                OriginStationId = stationPair.FromStationId,
                DestinationStationId = stationPair.ToStationId
            });

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task CalculateShortestRoute_WithOperatorToken_ReturnsOk()
    {
        var stationPair = await CreateStationPairAsync();

        await CreateRouteAsync(
            stationPair.FromStationId,
            stationPair.ToStationId,
            4m);

        var token = await CreateUserAndGetAccessTokenAsync("Operator");

        var response = await SendRequestAsync(
            token,
            stationPair.FromStationId,
            stationPair.ToStationId);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task CalculateShortestRoute_WithAdminToken_ReturnsOk()
    {
        var stationPair = await CreateStationPairAsync();

        await CreateRouteAsync(
            stationPair.FromStationId,
            stationPair.ToStationId,
            4m);

        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        var response = await SendRequestAsync(
            token,
            stationPair.FromStationId,
            stationPair.ToStationId);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    // ---------------------------------------------------------
    // TEST DATA HELPERS
    // ---------------------------------------------------------

    private async Task<(int FromStationId, int ToStationId)>
        CreateStationPairAsync()
    {
        var stations = await CreateFourStationsAsync();

        return (stations[0], stations[1]);
    }

    private async Task<List<int>> CreateFourStationsAsync()
    {
        using var scope = _fixture.Factory.Services.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<MTMSDbContext>();

        var uniqueId = Guid.NewGuid().ToString("N");

        var stations = new List<Station>
        {
            new()
            {
                StationCode = $"A{uniqueId[..9]}",
                StationName = $"Route A {uniqueId}",
                IsActive = true
            },
            new()
            {
                StationCode = $"B{uniqueId[..9]}",
                StationName = $"Route B {uniqueId}",
                IsActive = true
            },
            new()
            {
                StationCode = $"C{uniqueId[..9]}",
                StationName = $"Route C {uniqueId}",
                IsActive = true
            },
            new()
            {
                StationCode = $"D{uniqueId[..9]}",
                StationName = $"Route D {uniqueId}",
                IsActive = true
            }
        };

        dbContext.Stations.AddRange(stations);

        await dbContext.SaveChangesAsync();

        return stations.Select(s => s.Id).ToList();
    }

    private async Task CreateRouteAsync(
        int fromStationId,
        int toStationId,
        decimal distanceKm)
    {
        using var scope = _fixture.Factory.Services.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<MTMSDbContext>();

        var route = new StationRoute
        {
            FromStationId = fromStationId,
            ToStationId = toStationId,
            DistanceKm = distanceKm,
            IsActive = true
        };

        dbContext.StationRoutes.Add(route);

        await dbContext.SaveChangesAsync();
    }

    // ---------------------------------------------------------
    // AUTHENTICATION HELPER
    // ---------------------------------------------------------

    private async Task<string> CreateUserAndGetAccessTokenAsync(
        string role)
    {
        using var scope = _fixture.Factory.Services.CreateScope();

        var userManager = scope.ServiceProvider
            .GetRequiredService<UserManager<ApplicationUser>>();

        var roleManager = scope.ServiceProvider
            .GetRequiredService<RoleManager<IdentityRole>>();

        if (!await roleManager.RoleExistsAsync(role))
        {
            var roleResult = await roleManager.CreateAsync(
                new IdentityRole(role));

            Assert.True(
                roleResult.Succeeded,
                string.Join(", ",
                    roleResult.Errors.Select(e => e.Description)));
        }

        var uniqueId = Guid.NewGuid().ToString("N");

        var user = new ApplicationUser
        {
            UserName = $"routecalc-{uniqueId}@mtms.test",
            Email = $"routecalc-{uniqueId}@mtms.test",
            FullName = "Route Calculation API Test",
            EmailConfirmed = true,
            IsActive = true
        };

        var createResult = await userManager.CreateAsync(
            user,
            TestPassword);

        Assert.True(
            createResult.Succeeded,
            string.Join(", ",
                createResult.Errors.Select(e => e.Description)));

        var assignRoleResult = await userManager.AddToRoleAsync(
            user,
            role);

        Assert.True(
            assignRoleResult.Succeeded,
            string.Join(", ",
                assignRoleResult.Errors.Select(e => e.Description)));

        var loginResponse = await _fixture.Client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new
            {
                Email = user.Email,
                Password = TestPassword
            });

        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

        var loginJson = await loginResponse.Content
            .ReadFromJsonAsync<JsonElement>();

        return loginJson.GetProperty("accessToken").GetString()!;
    }

    // ---------------------------------------------------------
    // HTTP HELPER
    // ---------------------------------------------------------

    private async Task<HttpResponseMessage> SendRequestAsync(
        string token,
        int originStationId,
        int destinationStationId)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            Endpoint);

        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        request.Content = JsonContent.Create(new
        {
            OriginStationId = originStationId,
            DestinationStationId = destinationStationId
        });

        return await _fixture.Client.SendAsync(request);
    }
}
