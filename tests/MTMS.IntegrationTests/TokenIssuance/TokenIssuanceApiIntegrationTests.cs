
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

namespace MTMS.IntegrationTests.TokenIssuance;

public class TokenIssuanceApiIntegrationTests
    : IClassFixture<MTMSApiTestFixture>
{
    private readonly MTMSApiTestFixture _fixture;

    private const string TestPassword = "Api@Test123!";
    private const string BaseUrl = "/api/v1/token-issuance";

    public TokenIssuanceApiIntegrationTests(
        MTMSApiTestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task IssueToken_WithValidJourney_ReturnsCreatedAndPersistsToken()
    {
        var journey = await CreateJourneyAsync();

        var accessToken =
            await CreateUserAndGetAccessTokenAsync("Admin");

        var request = CreateTokenRequest(journey);

        var response = await SendAsync(
            HttpMethod.Post,
            BaseUrl,
            accessToken,
            request);

        Assert.Equal(
            HttpStatusCode.Created,
            response.StatusCode);

        var json =
            await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.True(json.GetProperty("id").GetInt32() > 0);

        var tokenNumber =
            json.GetProperty("tokenNumber").GetString();

        Assert.False(string.IsNullOrWhiteSpace(tokenNumber));

        Assert.Equal(
            journey.OriginStationId,
            json.GetProperty("originStationId").GetInt32());

        Assert.Equal(
            journey.DestinationStationId,
            json.GetProperty("destinationStationId").GetInt32());

        Assert.Equal(
            journey.FareProduct,
            json.GetProperty("fareProduct").GetString());

        var returnedPolicyId =
        json.GetProperty("farePolicyId").GetInt32();

        Assert.True(returnedPolicyId > 0);

        var returnedFareSlabId =
        json.GetProperty("fareSlabId").GetInt32();

        Assert.True(returnedFareSlabId > 0);

        Assert.Equal(
            "Cash",
            json.GetProperty("paymentMethod").GetString());

        Assert.Equal(
            "Issued",
            json.GetProperty("status").GetString());

        using var scope =
            _fixture.Factory.Services.CreateScope();

        var db =
            scope.ServiceProvider.GetRequiredService<MTMSDbContext>();

        var savedToken = await db.TokenTransactions
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.TokenNumber == tokenNumber);

        Assert.NotNull(savedToken);

        Assert.Equal(
            journey.OriginStationId,
            savedToken.OriginStationId);

        Assert.Equal(
            journey.DestinationStationId,
            savedToken.DestinationStationId);

        Assert.Equal("Cash", savedToken.PaymentMethod);
        Assert.Equal("Issued", savedToken.Status);

        Assert.Equal(
    returnedPolicyId,
    savedToken.FarePolicyId);

        Assert.Equal(
            returnedFareSlabId,
            savedToken.FareSlabId);
    }

    [Fact]
    public async Task IssueToken_WithOperatorToken_ReturnsCreated()
    {
        var journey = await CreateJourneyAsync();

        var accessToken =
            await CreateUserAndGetAccessTokenAsync("Operator");

        var response = await SendAsync(
            HttpMethod.Post,
            BaseUrl,
            accessToken,
            CreateTokenRequest(journey));

        Assert.Equal(
            HttpStatusCode.Created,
            response.StatusCode);
    }

    [Fact]
    public async Task IssueToken_WithoutToken_ReturnsUnauthorized()
    {
        var journey = await CreateJourneyAsync();

        var response = await SendAsync(
            HttpMethod.Post,
            BaseUrl,
            body: CreateTokenRequest(journey));

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task IssueToken_WithSameOriginAndDestination_ReturnsBadRequest()
    {
        var accessToken =
            await CreateUserAndGetAccessTokenAsync("Admin");

        var request = new
        {
            OriginStationId = 1,
            DestinationStationId = 1,
            JourneyDate = DateTime.Today,
            FareProduct = "Standard"
        };

        var response = await SendAsync(
            HttpMethod.Post,
            BaseUrl,
            accessToken,
            request);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task IssueToken_WithInvalidStationId_ReturnsBadRequest()
    {
        var accessToken =
            await CreateUserAndGetAccessTokenAsync("Admin");

        var request = new
        {
            OriginStationId = 0,
            DestinationStationId = 2,
            JourneyDate = DateTime.Today,
            FareProduct = "Standard"
        };

        var response = await SendAsync(
            HttpMethod.Post,
            BaseUrl,
            accessToken,
            request);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task IssueToken_WithYesterdayJourneyDate_ReturnsBadRequest()
    {
        var journey = await CreateJourneyAsync();

        var accessToken =
            await CreateUserAndGetAccessTokenAsync("Admin");

        var request = new
        {
            OriginStationId = journey.OriginStationId,
            DestinationStationId = journey.DestinationStationId,
            JourneyDate = DateTime.Today.AddDays(-1),
            FareProduct = journey.FareProduct
        };

        var response = await SendAsync(
            HttpMethod.Post,
            BaseUrl,
            accessToken,
            request);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task IssueToken_WithTomorrowJourneyDate_ReturnsBadRequest()
    {
        var journey = await CreateJourneyAsync();

        var accessToken =
            await CreateUserAndGetAccessTokenAsync("Admin");

        var request = new
        {
            OriginStationId = journey.OriginStationId,
            DestinationStationId = journey.DestinationStationId,
            JourneyDate = DateTime.Today.AddDays(1),
            FareProduct = journey.FareProduct
        };

        var response = await SendAsync(
            HttpMethod.Post,
            BaseUrl,
            accessToken,
            request);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task IssueToken_WithUnsupportedFareProduct_ReturnsBadRequest()
    {
        var journey = await CreateJourneyAsync();

        var accessToken =
            await CreateUserAndGetAccessTokenAsync("Admin");

        var request = new
        {
            OriginStationId = journey.OriginStationId,
            DestinationStationId = journey.DestinationStationId,
            JourneyDate = DateTime.Today,
            FareProduct = "Premium"
        };

        var response = await SendAsync(
            HttpMethod.Post,
            BaseUrl,
            accessToken,
            request);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task IssueToken_WithDisconnectedStations_ReturnsNotFound()
    {
        var stations = await CreateStationsAsync();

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
            BaseUrl,
            accessToken,
            request);

        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    private async Task<JourneyData> CreateJourneyAsync()
    {
        var stations = await CreateStationsAsync();

        await CreateRouteAsync(
            stations.OriginStationId,
            stations.DestinationStationId,
            2.5m);

        var policy = await CreatePolicyAsync();

        var slabs =
            await CreateCompleteFareSlabsAsync(policy.Id);

        return new JourneyData(
            stations.OriginStationId,
            stations.DestinationStationId,
            policy.Id,
            slabs.FirstSlabId,
            policy.FareProduct);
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
            PolicyName = $"Token Test Policy {Guid.NewGuid():N}",
            FareProduct = "Standard",
            EffectiveFrom = DateTime.Today,
            EffectiveTo = DateTime.Today,
            IsActive = true
        };

        db.FarePolicies.Add(policy);

        await db.SaveChangesAsync();

        return policy;
    }

    private async Task<(int FirstSlabId, int SecondSlabId)>
        CreateCompleteFareSlabsAsync(int farePolicyId)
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

        return (firstSlab.Id, secondSlab.Id);
    }

    private static object CreateTokenRequest(JourneyData journey)
    {
        return new
        {
            OriginStationId = journey.OriginStationId,
            DestinationStationId = journey.DestinationStationId,
            JourneyDate = DateTime.Today,
            FareProduct = journey.FareProduct
        };
    }

    private async Task<string> CreateUserAndGetAccessTokenAsync(
        string role)
    {
        var email = $"tokenissue-{Guid.NewGuid():N}@example.com";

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
                FullName = "Token Issuance Integration Test",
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

    private sealed record JourneyData(
        int OriginStationId,
        int DestinationStationId,
        int PolicyId,
        int FirstSlabId,
        string FareProduct);
}
