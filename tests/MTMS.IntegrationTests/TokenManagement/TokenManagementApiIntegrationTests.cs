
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

using Xunit;

namespace MTMS.IntegrationTests.TokenManagement;

public class TokenManagementApiIntegrationTests
    : IClassFixture<MTMSApiTestFixture>
{
    private readonly MTMSApiTestFixture _fixture;

    private const string TestPassword = "Api@Test123!";
    private const string BaseUrl = "/api/v1/token-management";

    public TokenManagementApiIntegrationTests(
        MTMSApiTestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task GetAllTokens_WithAdminToken_ReturnsOk()
    {
        var issuedToken = await CreateAndIssueTestTokenAsync();

        var accessToken =
            await CreateUserAndGetAccessTokenAsync("Admin");

        var response = await SendAsync(
            HttpMethod.Get,
            BaseUrl,
            accessToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var json =
            await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.True(json.GetArrayLength() > 0);

        Assert.Contains(
            json.EnumerateArray(),
            item => item.GetProperty("tokenNumber").GetString()
                    == issuedToken.TokenNumber);
    }

    [Fact]
    public async Task GetAllTokens_WithOperatorToken_ReturnsOk()
    {
        var accessToken =
            await CreateUserAndGetAccessTokenAsync("Operator");

        var response = await SendAsync(
            HttpMethod.Get,
            BaseUrl,
            accessToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task GetAllTokens_WithoutToken_ReturnsUnauthorized()
    {
        var response = await SendAsync(
            HttpMethod.Get,
            BaseUrl);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task SearchTokens_WithTokenNumber_ReturnsMatchingToken()
    {
        var issuedToken = await CreateAndIssueTestTokenAsync();

        var accessToken =
            await CreateUserAndGetAccessTokenAsync("Admin");

        var url =
            $"{BaseUrl}?searchTerm={Uri.EscapeDataString(issuedToken.TokenNumber)}";

        var response = await SendAsync(
            HttpMethod.Get,
            url,
            accessToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var json =
            await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Contains(
            json.EnumerateArray(),
            item => item.GetProperty("tokenNumber").GetString()
                    == issuedToken.TokenNumber);
    }

    [Fact]
    public async Task SearchTokens_WithOriginStationName_ReturnsMatchingToken()
    {
        var issuedToken = await CreateAndIssueTestTokenAsync();

        var accessToken =
            await CreateUserAndGetAccessTokenAsync("Admin");

        var url =
            $"{BaseUrl}?searchTerm={Uri.EscapeDataString(issuedToken.OriginStationName)}";

        var response = await SendAsync(
            HttpMethod.Get,
            url,
            accessToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var json =
            await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Contains(
            json.EnumerateArray(),
            item => item.GetProperty("tokenNumber").GetString()
                    == issuedToken.TokenNumber);
    }

    [Fact]
    public async Task SearchTokens_WithDestinationStationName_ReturnsMatchingToken()
    {
        var issuedToken = await CreateAndIssueTestTokenAsync();

        var accessToken =
            await CreateUserAndGetAccessTokenAsync("Admin");

        var url =
            $"{BaseUrl}?searchTerm={Uri.EscapeDataString(issuedToken.DestinationStationName)}";

        var response = await SendAsync(
            HttpMethod.Get,
            url,
            accessToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var json =
            await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Contains(
            json.EnumerateArray(),
            item => item.GetProperty("tokenNumber").GetString()
                    == issuedToken.TokenNumber);
    }

    [Fact]
    public async Task GetTokenByNumber_WithExistingToken_ReturnsOk()
    {
        var issuedToken = await CreateAndIssueTestTokenAsync();

        var accessToken =
            await CreateUserAndGetAccessTokenAsync("Admin");

        var url =
            $"{BaseUrl}/{Uri.EscapeDataString(issuedToken.TokenNumber)}";

        var response = await SendAsync(
            HttpMethod.Get,
            url,
            accessToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var json =
            await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(
            issuedToken.TokenNumber,
            json.GetProperty("tokenNumber").GetString());

        Assert.Equal(
            issuedToken.OriginStationName,
            json.GetProperty("originStationName").GetString());

        Assert.Equal(
            issuedToken.DestinationStationName,
            json.GetProperty("destinationStationName").GetString());

        Assert.Equal(
            "Issued",
            json.GetProperty("status").GetString());
    }

    [Fact]
    public async Task GetTokenByNumber_WithUnknownToken_ReturnsNotFound()
    {
        var accessToken =
            await CreateUserAndGetAccessTokenAsync("Admin");

        var response = await SendAsync(
            HttpMethod.Get,
            $"{BaseUrl}/INVALID-TOKEN-{Guid.NewGuid():N}",
            accessToken);

        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    private async Task<IssuedTokenData> CreateAndIssueTestTokenAsync()
    {
        var stations = await CreateStationsAsync();

        await CreateRouteAsync(
            stations.OriginStationId,
            stations.DestinationStationId,
            2.5m);

        var policy = await CreatePolicyAsync();

        await CreateCompleteFareSlabsAsync(policy.Id);

        var accessToken =
            await CreateUserAndGetAccessTokenAsync("Admin");

        var request = new
        {
            OriginStationId = stations.OriginStationId,
            DestinationStationId = stations.DestinationStationId,
            JourneyDate = DateTime.Today,
            FareProduct = "Standard"
        };

        var response = await SendAsync(
            HttpMethod.Post,
            "/api/v1/token-issuance",
            accessToken,
            request);

        Assert.Equal(
            HttpStatusCode.Created,
            response.StatusCode);

        var json =
            await response.Content.ReadFromJsonAsync<JsonElement>();

        return new IssuedTokenData(
            json.GetProperty("tokenNumber").GetString()!,
            json.GetProperty("originStationName").GetString()!,
            json.GetProperty("destinationStationName").GetString()!);
    }

    private async Task<(int OriginStationId, int DestinationStationId)>
        CreateStationsAsync()
    {
        using var scope =
            _fixture.Factory.Services.CreateScope();

        var db =
            scope.ServiceProvider.GetRequiredService<MTMSDbContext>();

        var origin = new Station
        {
            StationCode = $"O{Guid.NewGuid():N}"[..10],
            StationName = $"Origin {Guid.NewGuid():N}"[..20],
            IsActive = true
        };

        var destination = new Station
        {
            StationCode = $"D{Guid.NewGuid():N}"[..10],
            StationName = $"Destination {Guid.NewGuid():N}"[..20],
            IsActive = true
        };

        db.Stations.AddRange(origin, destination);

        await db.SaveChangesAsync();

        return (origin.Id, destination.Id);
    }

    private async Task CreateRouteAsync(
        int originStationId,
        int destinationStationId,
        decimal distanceKm)
    {
        using var scope =
            _fixture.Factory.Services.CreateScope();

        var db =
            scope.ServiceProvider.GetRequiredService<MTMSDbContext>();

        var route = new StationRoute
        {
            FromStationId = originStationId,
            ToStationId = destinationStationId,
            DistanceKm = distanceKm,
            IsActive = true
        };

        db.StationRoutes.Add(route);

        await db.SaveChangesAsync();
    }

    private async Task<FarePolicy> CreatePolicyAsync()
    {
        using var scope =
            _fixture.Factory.Services.CreateScope();

        var db =
            scope.ServiceProvider.GetRequiredService<MTMSDbContext>();

        var policy = new FarePolicy
        {
            PolicyName = $"Token Management Test {Guid.NewGuid():N}",
            FareProduct = "Standard",
            EffectiveFrom = DateTime.Today,
            EffectiveTo = DateTime.Today,
            IsActive = true
        };

        db.FarePolicies.Add(policy);

        await db.SaveChangesAsync();

        return policy;
    }

    private async Task CreateCompleteFareSlabsAsync(int farePolicyId)
    {
        using var scope =
            _fixture.Factory.Services.CreateScope();

        var db =
            scope.ServiceProvider.GetRequiredService<MTMSDbContext>();

        var firstSlab = new FareSlab
        {
            FarePolicyId = farePolicyId,
            MinimumDistanceKm = 0,
            MaximumDistanceKm = 5,
            WeekdayFare = 21,
            SundayHolidayFare = 15
        };

        var secondSlab = new FareSlab
        {
            FarePolicyId = farePolicyId,
            MinimumDistanceKm = 5,
            MaximumDistanceKm = null,
            WeekdayFare = 32,
            SundayHolidayFare = 25
        };

        db.FareSlabs.AddRange(firstSlab, secondSlab);

        await db.SaveChangesAsync();
    }

    private async Task<string> CreateUserAndGetAccessTokenAsync(
        string role)
    {
        var email = $"tokenmgmt-{Guid.NewGuid():N}@example.com";

        using (var scope =
            _fixture.Factory.Services.CreateScope())
        {
            var userManager =
                scope.ServiceProvider
                    .GetRequiredService<UserManager<ApplicationUser>>();

            var roleManager =
                scope.ServiceProvider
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

            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FullName = "Token Management Integration Test",
                IsActive = true
            };

            var createResult = await userManager.CreateAsync(
                user,
                TestPassword);

            Assert.True(
                createResult.Succeeded,
                string.Join(", ", createResult.Errors.Select(
                    x => x.Description)));

            var roleResultForUser = await userManager.AddToRoleAsync(
                user,
                role);

            Assert.True(
                roleResultForUser.Succeeded,
                string.Join(", ", roleResultForUser.Errors.Select(
                    x => x.Description)));
        }

        var loginResponse = await _fixture.Client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new
            {
                Email = email,
                Password = TestPassword
            });

        Assert.Equal(
            HttpStatusCode.OK,
            loginResponse.StatusCode);

        var loginJson =
            await loginResponse.Content.ReadFromJsonAsync<JsonElement>();

        return loginJson.GetProperty("accessToken").GetString()!;
    }

    private async Task<HttpResponseMessage> SendAsync(
        HttpMethod method,
        string url,
        string? token = null,
        object? body = null)
    {
        using var request =
            new HttpRequestMessage(method, url);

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

    private sealed record IssuedTokenData(
        string TokenNumber,
        string OriginStationName,
        string DestinationStationName);
}
