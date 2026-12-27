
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

namespace MTMS.IntegrationTests.Stations;

public class StationsApiIntegrationTests
    : IClassFixture<MTMSApiTestFixture>
{
    private readonly MTMSApiTestFixture _fixture;

    private const string TestPassword = "Api@Test123!";

    public StationsApiIntegrationTests(
        MTMSApiTestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task GetAllStations_WithAdminToken_ReturnsStations()
    {
        var station = await CreateStationRecordAsync();
        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        using var response = await SendAsync(
            HttpMethod.Get,
            "/api/v1/stations",
            token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        var exists = document.RootElement
            .EnumerateArray()
            .Any(item =>
                item.GetProperty("id").GetInt32() == station.Id);

        Assert.True(exists);
    }

    [Fact]
    public async Task GetStationById_WithExistingId_ReturnsStation()
    {
        var station = await CreateStationRecordAsync();
        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        using var response = await SendAsync(
            HttpMethod.Get,
            $"/api/v1/stations/{station.Id}",
            token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        Assert.Equal(
            station.Id,
            document.RootElement.GetProperty("id").GetInt32());

        Assert.Equal(
            station.StationCode,
            document.RootElement.GetProperty("stationCode").GetString());
    }

    [Fact]
    public async Task GetStationById_WithUnknownId_ReturnsNotFound()
    {
        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        using var response = await SendAsync(
            HttpMethod.Get,
            "/api/v1/stations/2147483647",
            token);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task SearchStations_WithMatchingSearchTerm_ReturnsResults()
    {
        var station = await CreateStationRecordAsync();
        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        using var response = await SendAsync(
            HttpMethod.Get,
            $"/api/v1/stations?search={Uri.EscapeDataString(station.StationCode)}",
            token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        var exists = document.RootElement
            .EnumerateArray()
            .Any(item =>
                item.GetProperty("id").GetInt32() == station.Id);

        Assert.True(exists);
    }

    [Fact]
    public async Task CreateStation_WithValidRequest_ReturnsCreated()
    {
        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        var stationCode = NewStationCode();
        var stationName = $"API Created Station {Guid.NewGuid():N}";

        using var response = await SendAsync(
            HttpMethod.Post,
            "/api/v1/stations",
            token,
            new
            {
                stationCode,
                stationName
            });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        Assert.Equal(
            stationCode,
            document.RootElement.GetProperty("stationCode").GetString());

        Assert.Equal(
            stationName,
            document.RootElement.GetProperty("stationName").GetString());

        Assert.True(
            document.RootElement.GetProperty("id").GetInt32() > 0);
    }

    [Fact]
    public async Task CreateStation_WithDuplicateCode_ReturnsConflict()
    {
        var station = await CreateStationRecordAsync();
        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        using var response = await SendAsync(
            HttpMethod.Post,
            "/api/v1/stations",
            token,
            new
            {
                stationCode = station.StationCode,
                stationName = "Duplicate Test Station"
            });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task CreateStation_WithInvalidRequest_ReturnsBadRequest()
    {
        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        using var response = await SendAsync(
            HttpMethod.Post,
            "/api/v1/stations",
            token,
            new
            {
                stationCode = "",
                stationName = ""
            });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task UpdateStation_WithValidRequest_ReturnsNoContent()
    {
        var station = await CreateStationRecordAsync();
        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        var updatedCode = NewStationCode();
        var updatedName = $"Updated Station {Guid.NewGuid():N}";

        using var response = await SendAsync(
            HttpMethod.Put,
            $"/api/v1/stations/{station.Id}",
            token,
            new
            {
                stationCode = updatedCode,
                stationName = updatedName,
                isActive = true
            });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        using var scope = _fixture.Factory.Services.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<MTMSDbContext>();

        var updatedStation = await dbContext.Stations
            .AsNoTracking()
            .SingleAsync(s => s.Id == station.Id);

        Assert.Equal(updatedCode, updatedStation.StationCode);
        Assert.Equal(updatedName, updatedStation.StationName);
    }

    [Fact]
    public async Task UpdateStation_WithUnknownId_ReturnsNotFound()
    {
        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        using var response = await SendAsync(
            HttpMethod.Put,
            "/api/v1/stations/2147483647",
            token,
            new
            {
                stationCode = NewStationCode(),
                stationName = "Unknown Station",
                isActive = true
            });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task UpdateStation_WithDuplicateCode_ReturnsConflict()
    {
        var firstStation = await CreateStationRecordAsync();
        var secondStation = await CreateStationRecordAsync();

        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        using var response = await SendAsync(
            HttpMethod.Put,
            $"/api/v1/stations/{firstStation.Id}",
            token,
            new
            {
                stationCode = secondStation.StationCode,
                stationName = firstStation.StationName,
                isActive = true
            });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task DeactivateStation_WithExistingId_ReturnsNoContent()
    {
        var station = await CreateStationRecordAsync();
        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        using var response = await SendAsync(
            HttpMethod.Delete,
            $"/api/v1/stations/{station.Id}",
            token);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        using var scope = _fixture.Factory.Services.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<MTMSDbContext>();

        var deactivatedStation = await dbContext.Stations
            .AsNoTracking()
            .SingleAsync(s => s.Id == station.Id);

        Assert.False(deactivatedStation.IsActive);
    }

    [Fact]
    public async Task DeactivateStation_WithUnknownId_ReturnsNotFound()
    {
        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        using var response = await SendAsync(
            HttpMethod.Delete,
            "/api/v1/stations/2147483647",
            token);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetAllStations_WithoutToken_ReturnsUnauthorized()
    {
        using var response = await SendAsync(
            HttpMethod.Get,
            "/api/v1/stations");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetAllStations_WithOperatorToken_ReturnsOk()
    {
        var token = await CreateUserAndGetAccessTokenAsync("Operator");

        using var response = await SendAsync(
            HttpMethod.Get,
            "/api/v1/stations",
            token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task CreateStation_WithOperatorToken_ReturnsForbidden()
    {
        var token = await CreateUserAndGetAccessTokenAsync("Operator");

        using var response = await SendAsync(
            HttpMethod.Post,
            "/api/v1/stations",
            token,
            new
            {
                stationCode = NewStationCode(),
                stationName = "Operator Restricted Station"
            });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    private async Task<Station> CreateStationRecordAsync()
    {
        using var scope = _fixture.Factory.Services.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<MTMSDbContext>();

        var station = new Station
        {
            StationCode = NewStationCode(),
            StationName = $"API Test Station {Guid.NewGuid():N}",
            IsActive = true
        };

        dbContext.Stations.Add(station);

        await dbContext.SaveChangesAsync();

        return station;
    }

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
                string.Join("; ", roleResult.Errors.Select(
                    error => error.Description)));
        }

        var email = $"stations-{Guid.NewGuid():N}@mtms.test";

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FullName = "Stations API Test User",
            IsActive = true
        };

        var createResult = await userManager.CreateAsync(
            user,
            TestPassword);

        Assert.True(
            createResult.Succeeded,
            string.Join("; ", createResult.Errors.Select(
                error => error.Description)));

        var roleAssignment = await userManager.AddToRoleAsync(
            user,
            role);

        Assert.True(
            roleAssignment.Succeeded,
            string.Join("; ", roleAssignment.Errors.Select(
                error => error.Description)));

        using var response = await _fixture.Client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new
            {
                email,
                password = TestPassword
            });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        return document.RootElement
            .GetProperty("accessToken")
            .GetString()!;
    }

    private async Task<HttpResponseMessage> SendAsync(
        HttpMethod method,
        string url,
        string? accessToken = null,
        object? body = null)
    {
        using var request = new HttpRequestMessage(method, url);

        if (!string.IsNullOrWhiteSpace(accessToken))
        {
            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", accessToken);
        }

        if (body != null)
        {
            request.Content = JsonContent.Create(body);
        }

        return await _fixture.Client.SendAsync(request);
    }

    private static string NewStationCode()
    {
        return $"T{Guid.NewGuid():N}"[..10].ToUpperInvariant();
    }
}
