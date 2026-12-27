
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

namespace MTMS.IntegrationTests.StationRoutes;

public class StationRoutesApiIntegrationTests
    : IClassFixture<MTMSApiTestFixture>
{
    private readonly MTMSApiTestFixture _fixture;

    private const string TestPassword = "Api@Test123!";

    public StationRoutesApiIntegrationTests(
        MTMSApiTestFixture fixture)
    {
        _fixture = fixture;
    }

    // ---------------------------------------------------------
    // GET ALL ROUTES
    // ---------------------------------------------------------

    [Fact]
    public async Task GetAllRoutes_WithAdminToken_ReturnsOk()
    {
        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        var response = await SendAsync(
            HttpMethod.Get,
            "/api/v1/station-routes",
            token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    // ---------------------------------------------------------
    // GET ROUTE BY ID
    // ---------------------------------------------------------

    [Fact]
    public async Task GetRouteById_WithExistingId_ReturnsOk()
    {
        var routeId = await CreateRouteRecordAsync();
        var token = await CreateUserAndGetAccessTokenAsync("Operator");

        var response = await SendAsync(
            HttpMethod.Get,
            $"/api/v1/station-routes/{routeId}",
            token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(routeId, json.GetProperty("id").GetInt32());
    }

    [Fact]
    public async Task GetRouteById_WithUnknownId_ReturnsNotFound()
    {
        var token = await CreateUserAndGetAccessTokenAsync("Operator");

        var response = await SendAsync(
            HttpMethod.Get,
            "/api/v1/station-routes/999999",
            token);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // ---------------------------------------------------------
    // CREATE ROUTE
    // ---------------------------------------------------------

    [Fact]
    public async Task CreateRoute_WithValidData_ReturnsCreated()
    {
        var (fromStationId, toStationId) =
            await CreateStationPairAsync();

        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        var request = new
        {
            FromStationId = fromStationId,
            ToStationId = toStationId,
            DistanceKm = 5.5m
        };

        var response = await SendAsync(
            HttpMethod.Post,
            "/api/v1/station-routes",
            token,
            request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.True(json.GetProperty("id").GetInt32() > 0);
    }

    [Fact]
    public async Task CreateRoute_WithDuplicateRoute_ReturnsConflict()
    {
        var (fromStationId, toStationId) =
            await CreateStationPairAsync();

        await CreateRouteRecordAsync(
            fromStationId,
            toStationId);

        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        var request = new
        {
            FromStationId = fromStationId,
            ToStationId = toStationId,
            DistanceKm = 6.0m
        };

        var response = await SendAsync(
            HttpMethod.Post,
            "/api/v1/station-routes",
            token,
            request);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task CreateRoute_WithInvalidData_ReturnsBadRequest()
    {
        var (fromStationId, _) =
            await CreateStationPairAsync();

        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        var request = new
        {
            FromStationId = fromStationId,
            ToStationId = fromStationId,
            DistanceKm = 5.0m
        };

        var response = await SendAsync(
            HttpMethod.Post,
            "/api/v1/station-routes",
            token,
            request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // ---------------------------------------------------------
    // UPDATE ROUTE
    // ---------------------------------------------------------

    [Fact]
    public async Task UpdateRoute_WithValidData_ReturnsNoContent()
    {
        var routeId = await CreateRouteRecordAsync();

        var (newFromStationId, newToStationId) =
            await CreateStationPairAsync();

        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        var request = new
        {
            FromStationId = newFromStationId,
            ToStationId = newToStationId,
            DistanceKm = 8.5m,
            IsActive = true
        };

        var response = await SendAsync(
            HttpMethod.Put,
            $"/api/v1/station-routes/{routeId}",
            token,
            request);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        using var scope = _fixture.Factory.Services.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<MTMSDbContext>();

        var updatedRoute = await dbContext.StationRoutes
            .AsNoTracking()
            .FirstAsync(r => r.Id == routeId);

        Assert.Equal(newFromStationId, updatedRoute.FromStationId);
        Assert.Equal(newToStationId, updatedRoute.ToStationId);
        Assert.Equal(8.5m, updatedRoute.DistanceKm);
    }

    [Fact]
    public async Task UpdateRoute_WithUnknownId_ReturnsNotFound()
    {
        var (fromStationId, toStationId) =
            await CreateStationPairAsync();

        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        var request = new
        {
            FromStationId = fromStationId,
            ToStationId = toStationId,
            DistanceKm = 5.0m,
            IsActive = true
        };

        var response = await SendAsync(
            HttpMethod.Put,
            "/api/v1/station-routes/999999",
            token,
            request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task UpdateRoute_WithDuplicateRoute_ReturnsConflict()
    {
        var (firstFrom, firstTo) =
            await CreateStationPairAsync();

        var (secondFrom, secondTo) =
            await CreateStationPairAsync();

        var routeId = await CreateRouteRecordAsync(
            firstFrom,
            firstTo);

        await CreateRouteRecordAsync(
            secondFrom,
            secondTo);

        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        var request = new
        {
            FromStationId = secondFrom,
            ToStationId = secondTo,
            DistanceKm = 7.0m,
            IsActive = true
        };

        var response = await SendAsync(
            HttpMethod.Put,
            $"/api/v1/station-routes/{routeId}",
            token,
            request);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    // ---------------------------------------------------------
    // DELETE ROUTE
    // ---------------------------------------------------------

    [Fact]
    public async Task DeleteRoute_WithExistingId_ReturnsNoContent()
    {
        var routeId = await CreateRouteRecordAsync();

        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        var response = await SendAsync(
            HttpMethod.Delete,
            $"/api/v1/station-routes/{routeId}",
            token);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        using var scope = _fixture.Factory.Services.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<MTMSDbContext>();

        var route = await dbContext.StationRoutes
            .AsNoTracking()
            .FirstAsync(r => r.Id == routeId);

        Assert.False(route.IsActive);
    }

    [Fact]
    public async Task DeleteRoute_WithUnknownId_ReturnsNotFound()
    {
        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        var response = await SendAsync(
            HttpMethod.Delete,
            "/api/v1/station-routes/999999",
            token);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // ---------------------------------------------------------
    // AUTHORIZATION
    // ---------------------------------------------------------

    [Fact]
    public async Task GetAllRoutes_WithoutToken_ReturnsUnauthorized()
    {
        var response = await _fixture.Client.GetAsync(
            "/api/v1/station-routes");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task Operator_CanGetRoutes()
    {
        var token = await CreateUserAndGetAccessTokenAsync("Operator");

        var response = await SendAsync(
            HttpMethod.Get,
            "/api/v1/station-routes",
            token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Operator_CannotCreateRoute()
    {
        var (fromStationId, toStationId) =
            await CreateStationPairAsync();

        var token = await CreateUserAndGetAccessTokenAsync("Operator");

        var request = new
        {
            FromStationId = fromStationId,
            ToStationId = toStationId,
            DistanceKm = 5.0m
        };

        var response = await SendAsync(
            HttpMethod.Post,
            "/api/v1/station-routes",
            token,
            request);

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    [Fact]
    public async Task Operator_CannotUpdateRoute()
    {
        var routeId = await CreateRouteRecordAsync();

        var (fromStationId, toStationId) =
            await CreateStationPairAsync();

        var token = await CreateUserAndGetAccessTokenAsync("Operator");

        var request = new
        {
            FromStationId = fromStationId,
            ToStationId = toStationId,
            DistanceKm = 6.0m,
            IsActive = true
        };

        var response = await SendAsync(
            HttpMethod.Put,
            $"/api/v1/station-routes/{routeId}",
            token,
            request);

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    [Fact]
    public async Task Operator_CannotDeleteRoute()
    {
        var routeId = await CreateRouteRecordAsync();

        var token = await CreateUserAndGetAccessTokenAsync("Operator");

        var response = await SendAsync(
            HttpMethod.Delete,
            $"/api/v1/station-routes/{routeId}",
            token);

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    // ---------------------------------------------------------
    // TEST DATA HELPERS
    // ---------------------------------------------------------

    private async Task<(int FromStationId, int ToStationId)>
        CreateStationPairAsync()
    {
        using var scope = _fixture.Factory.Services.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<MTMSDbContext>();

        var uniqueId = Guid.NewGuid().ToString("N");

        var fromStation = new Station
        {
            StationCode = $"F{uniqueId[..9]}",
            StationName = $"Route From {uniqueId}",
            IsActive = true
        };

        var toStation = new Station
        {
            StationCode = $"T{uniqueId[..9]}",
            StationName = $"Route To {uniqueId}",
            IsActive = true
        };

        dbContext.Stations.AddRange(fromStation, toStation);

        await dbContext.SaveChangesAsync();

        return (fromStation.Id, toStation.Id);
    }

    private async Task<int> CreateRouteRecordAsync(
        int? fromStationId = null,
        int? toStationId = null)
    {
        if (fromStationId == null || toStationId == null)
        {
            var stationPair = await CreateStationPairAsync();

            fromStationId = stationPair.FromStationId;
            toStationId = stationPair.ToStationId;
        }

        using var scope = _fixture.Factory.Services.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<MTMSDbContext>();

        var route = new StationRoute
        {
            FromStationId = fromStationId.Value,
            ToStationId = toStationId.Value,
            DistanceKm = 5.0m,
            IsActive = true
        };

        dbContext.StationRoutes.Add(route);

        await dbContext.SaveChangesAsync();

        return route.Id;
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

        var roleExists = await roleManager.RoleExistsAsync(role);

        if (!roleExists)
        {
            var roleResult = await roleManager.CreateAsync(
                new IdentityRole(role));

            Assert.True(
                roleResult.Succeeded,
                string.Join(", ", roleResult.Errors.Select(e => e.Description)));
        }

        var uniqueId = Guid.NewGuid().ToString("N");

        var user = new ApplicationUser
        {
            UserName = $"route-{uniqueId}@mtms.test",
            Email = $"route-{uniqueId}@mtms.test",
            FullName = "Station Route API Test",
            EmailConfirmed = true,
            IsActive = true
        };

        var createResult = await userManager.CreateAsync(
            user,
            TestPassword);

        Assert.True(
            createResult.Succeeded,
            string.Join(", ", createResult.Errors.Select(e => e.Description)));

        var assignRoleResult = await userManager.AddToRoleAsync(
            user,
            role);

        Assert.True(
            assignRoleResult.Succeeded,
            string.Join(", ", assignRoleResult.Errors.Select(e => e.Description)));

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

    private async Task<HttpResponseMessage> SendAsync(
        HttpMethod method,
        string url,
        string? token = null,
        object? body = null)
    {
        using var request = new HttpRequestMessage(method, url);

        if (!string.IsNullOrWhiteSpace(token))
        {
            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", token);
        }

        if (body != null)
        {
            request.Content = JsonContent.Create(body);
        }

        return await _fixture.Client.SendAsync(request);
    }
}
