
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

namespace MTMS.IntegrationTests.StationLines;

public class StationLinesApiIntegrationTests
    : IClassFixture<MTMSApiTestFixture>
{
    private readonly MTMSApiTestFixture _fixture;

    private const string TestPassword = "Api@Test123!";

    public StationLinesApiIntegrationTests(
        MTMSApiTestFixture fixture)
    {
        _fixture = fixture;
    }

    // ---------------------------------------------------------
    // GET ALL STATIONS WITH LINES
    // ---------------------------------------------------------

    [Fact]
    public async Task GetAllStationsWithLines_ReturnsStationsAndAssignedLines()
    {
        var (stationId, lineId) =
            await CreateStationWithLinesAsync(1);

        var token = await CreateUserAndGetAccessTokenAsync("Operator");

        var response = await SendAsync(
            HttpMethod.Get,
            "/api/v1/station-lines",
            token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        var station = document.RootElement
            .EnumerateArray()
            .FirstOrDefault(x =>
                x.GetProperty("stationId").GetInt32() == stationId);

        Assert.NotEqual(default, station);

        var lines = station.GetProperty("metroLines")
            .EnumerateArray()
            .ToList();

        Assert.Contains(lines, x =>
            x.GetProperty("id").GetInt32() == lineId);
    }

    // ---------------------------------------------------------
    // GET STATION WITH LINES BY STATION ID
    // ---------------------------------------------------------

    [Fact]
    public async Task GetStationWithLines_ExistingStation_ReturnsStation()
    {
        var (stationId, lineId) =
            await CreateStationWithLinesAsync(1);

        var token = await CreateUserAndGetAccessTokenAsync("Operator");

        var response = await SendAsync(
            HttpMethod.Get,
            $"/api/v1/station-lines/station/{stationId}",
            token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        Assert.Equal(
            stationId,
            document.RootElement.GetProperty("stationId").GetInt32());

        Assert.Contains(
            document.RootElement.GetProperty("metroLines").EnumerateArray(),
            x => x.GetProperty("id").GetInt32() == lineId);
    }

    [Fact]
    public async Task GetStationWithLines_UnknownStation_ReturnsNotFound()
    {
        var token = await CreateUserAndGetAccessTokenAsync("Operator");

        var response = await SendAsync(
            HttpMethod.Get,
            "/api/v1/station-lines/station/999999",
            token);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // ---------------------------------------------------------
    // ASSIGN / REPLACE STATION LINES
    // ---------------------------------------------------------

    [Fact]
    public async Task AssignLines_ValidSelection_ReplacesExistingAssignments()
    {
        var (stationId, oldLineId) =
            await CreateStationWithLinesAsync(1);

        var newLineId = await CreateMetroLineAsync();

        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        var response = await SendAsync(
            HttpMethod.Put,
            $"/api/v1/station-lines/station/{stationId}",
            token,
            new { metroLineIds = new[] { newLineId } });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        using var scope = _fixture.Factory.Services.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<MTMSDbContext>();

        var assignments = await dbContext.StationLines
            .Where(x => x.StationId == stationId)
            .Select(x => x.MetroLineId)
            .ToListAsync();

        Assert.Single(assignments);
        Assert.Contains(newLineId, assignments);
        Assert.DoesNotContain(oldLineId, assignments);
    }

    [Fact]
    public async Task AssignLines_UnknownStation_ReturnsBadRequest()
    {
        var lineId = await CreateMetroLineAsync();

        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        var response = await SendAsync(
            HttpMethod.Put,
            "/api/v1/station-lines/station/999999",
            token,
            new { metroLineIds = new[] { lineId } });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task AssignLines_InactiveStation_ReturnsBadRequest()
    {
        var stationId = await CreateStationAsync(isActive: false);
        var lineId = await CreateMetroLineAsync();

        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        var response = await SendAsync(
            HttpMethod.Put,
            $"/api/v1/station-lines/station/{stationId}",
            token,
            new { metroLineIds = new[] { lineId } });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task AssignLines_InvalidMetroLine_ReturnsBadRequest()
    {
        var stationId = await CreateStationAsync();

        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        var response = await SendAsync(
            HttpMethod.Put,
            $"/api/v1/station-lines/station/{stationId}",
            token,
            new { metroLineIds = new[] { 999999 } });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task AssignLines_InactiveMetroLine_ReturnsBadRequest()
    {
        var stationId = await CreateStationAsync();
        var lineId = await CreateMetroLineAsync(isActive: false);

        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        var response = await SendAsync(
            HttpMethod.Put,
            $"/api/v1/station-lines/station/{stationId}",
            token,
            new { metroLineIds = new[] { lineId } });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task AssignLines_EmptySelection_ReturnsBadRequest()
    {
        var stationId = await CreateStationAsync();

        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        var response = await SendAsync(
            HttpMethod.Put,
            $"/api/v1/station-lines/station/{stationId}",
            token,
            new { metroLineIds = Array.Empty<int>() });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // ---------------------------------------------------------
    // GET STATIONS BY METRO LINE
    // ---------------------------------------------------------

    [Fact]
    public async Task GetStationsByLine_ExistingLine_ReturnsAssignedStations()
    {
        var (stationId, lineId) =
            await CreateStationWithLinesAsync(1);

        var token = await CreateUserAndGetAccessTokenAsync("Operator");

        var response = await SendAsync(
            HttpMethod.Get,
            $"/api/v1/station-lines/line/{lineId}",
            token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        Assert.Contains(
            document.RootElement.EnumerateArray(),
            x => x.GetProperty("stationId").GetInt32() == stationId);
    }

    [Fact]
    public async Task GetStationsByLine_UnknownLine_ReturnsEmptyList()
    {
        var token = await CreateUserAndGetAccessTokenAsync("Operator");

        var response = await SendAsync(
            HttpMethod.Get,
            "/api/v1/station-lines/line/999999",
            token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        Assert.Equal(
            JsonValueKind.Array,
            document.RootElement.ValueKind);

        Assert.Empty(document.RootElement.EnumerateArray());
    }

    // ---------------------------------------------------------
    // GET INTERCHANGE STATIONS
    // ---------------------------------------------------------

    [Fact]
    public async Task GetInterchangeStations_ReturnsStationsWithMultipleLines()
    {
        var (stationId, _) =
            await CreateStationWithLinesAsync(2);

        var token = await CreateUserAndGetAccessTokenAsync("Operator");

        var response = await SendAsync(
            HttpMethod.Get,
            "/api/v1/station-lines/interchanges",
            token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        var interchange = document.RootElement
            .EnumerateArray()
            .FirstOrDefault(x =>
                x.GetProperty("stationId").GetInt32() == stationId);

        Assert.NotEqual(default, interchange);

        Assert.True(
            interchange.GetProperty("metroLines").GetArrayLength() >= 2);
    }

    // ---------------------------------------------------------
    // AUTHENTICATION AND AUTHORIZATION
    // ---------------------------------------------------------

    [Fact]
    public async Task GetAllStationsWithLines_WithoutToken_ReturnsUnauthorized()
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            "/api/v1/station-lines");

        var response = await _fixture.Client.SendAsync(request);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task Operator_GetAllStationsWithLines_ReturnsOk()
    {
        var token = await CreateUserAndGetAccessTokenAsync("Operator");

        var response = await SendAsync(
            HttpMethod.Get,
            "/api/v1/station-lines",
            token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Operator_AssignLines_ReturnsForbidden()
    {
        var stationId = await CreateStationAsync();
        var lineId = await CreateMetroLineAsync();

        var token = await CreateUserAndGetAccessTokenAsync("Operator");

        var response = await SendAsync(
            HttpMethod.Put,
            $"/api/v1/station-lines/station/{stationId}",
            token,
            new { metroLineIds = new[] { lineId } });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Admin_AssignLines_ReturnsNoContent()
    {
        var stationId = await CreateStationAsync();
        var lineId = await CreateMetroLineAsync();

        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        var response = await SendAsync(
            HttpMethod.Put,
            $"/api/v1/station-lines/station/{stationId}",
            token,
            new { metroLineIds = new[] { lineId } });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    // ---------------------------------------------------------
    // TEST DATA HELPERS
    // ---------------------------------------------------------

    private async Task<int> CreateStationAsync(
        bool isActive = true)
    {
        using var scope = _fixture.Factory.Services.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<MTMSDbContext>();

        var station = new Station
        {
            StationCode = CreateUniqueCode("S"),
            StationName = $"API Test Station {Guid.NewGuid():N}",
            IsActive = isActive
        };

        dbContext.Stations.Add(station);

        await dbContext.SaveChangesAsync();

        return station.Id;
    }

    private async Task<int> CreateMetroLineAsync(
        bool isActive = true)
    {
        using var scope = _fixture.Factory.Services.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<MTMSDbContext>();

        var line = new MetroLine
        {
            LineCode = CreateUniqueCode("L"),
            LineName = $"API Test Line {Guid.NewGuid():N}",
            IsActive = isActive
        };

        dbContext.MetroLines.Add(line);

        await dbContext.SaveChangesAsync();

        return line.Id;
    }

    private async Task<(int StationId, int FirstLineId)>
        CreateStationWithLinesAsync(int numberOfLines)
    {
        using var scope = _fixture.Factory.Services.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<MTMSDbContext>();

        var station = new Station
        {
            StationCode = CreateUniqueCode("S"),
            StationName = $"API Test Station {Guid.NewGuid():N}",
            IsActive = true
        };

        dbContext.Stations.Add(station);

        var lines = Enumerable.Range(1, numberOfLines)
            .Select(index => new MetroLine
            {
                LineCode = CreateUniqueCode("L"),
                LineName = $"API Test Line {index} {Guid.NewGuid():N}",
                IsActive = true
            })
            .ToList();

        dbContext.MetroLines.AddRange(lines);

        await dbContext.SaveChangesAsync();

        foreach (var line in lines)
        {
            dbContext.StationLines.Add(new StationLine
            {
                StationId = station.Id,
                MetroLineId = line.Id
            });
        }

        await dbContext.SaveChangesAsync();

        return (station.Id, lines[0].Id);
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
                string.Join(", ", roleResult.Errors.Select(
                    x => x.Description)));
        }

        var email = $"stationline-{Guid.NewGuid():N}@example.com";

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = "Station Line API Test User",
            EmailConfirmed = true,
            IsActive = true
        };

        var createResult = await userManager.CreateAsync(
            user,
            TestPassword);

        Assert.True(
            createResult.Succeeded,
            string.Join(", ", createResult.Errors.Select(
                x => x.Description)));

        var addRoleResult = await userManager.AddToRoleAsync(
            user,
            role);

        Assert.True(
            addRoleResult.Succeeded,
            string.Join(", ", addRoleResult.Errors.Select(
                x => x.Description)));

        var loginResponse = await _fixture.Client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new
            {
                email,
                password = TestPassword
            });

        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

        using var document = JsonDocument.Parse(
            await loginResponse.Content.ReadAsStringAsync());

        return document.RootElement
            .GetProperty("accessToken")
            .GetString()!;
    }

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

        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        return await _fixture.Client.SendAsync(request);
    }

    private static string CreateUniqueCode(string prefix)
    {
        return prefix + Guid.NewGuid().ToString("N")[..9];
    }
}
