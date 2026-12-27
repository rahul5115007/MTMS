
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
using HolidayCalendarEntity = MTMS.Domain.Entities.HolidayCalendar;

namespace MTMS.IntegrationTests.FareCalculation;

public class FareCalculationApiIntegrationTests
    : IClassFixture<MTMSApiTestFixture>
{
    private readonly MTMSApiTestFixture _fixture;

    private const string TestPassword = "Api@Test123!";
    private const string BaseUrl = "/api/v1/fare-calculation";

    public FareCalculationApiIntegrationTests(
        MTMSApiTestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task CalculateFare_WithValidWeekdayJourney_ReturnsOk()
    {
        var journey = await CreateJourneyAsync();

        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        var journeyDate = FindDateIn2040(DayOfWeek.Monday);

        var request = CreateFareRequest(journey, journeyDate);

        var response = await SendAsync(
            HttpMethod.Post,
            BaseUrl,
            token,
            request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(
            journey.OriginStationId,
            json.GetProperty("originStationId").GetInt32());

        Assert.Equal(
            journey.DestinationStationId,
            json.GetProperty("destinationStationId").GetInt32());

        Assert.Equal(
            2.5m,
            json.GetProperty("totalDistanceKm").GetDecimal());

        Assert.Equal(
            21m,
            json.GetProperty("fareAmount").GetDecimal());

        Assert.Equal(
            journey.FareProduct,
            json.GetProperty("fareProduct").GetString());

        Assert.Equal(
            "Weekday",
            json.GetProperty("fareCategory").GetString());

        Assert.Equal(
            journey.PolicyId,
            json.GetProperty("farePolicyId").GetInt32());

        Assert.Equal(
            journey.FirstSlabId,
            json.GetProperty("fareSlabId").GetInt32());

        Assert.Equal(
            2,
            json.GetProperty("stationNames").GetArrayLength());
    }

    [Fact]
    public async Task CalculateFare_WithSundayJourney_ReturnsSundayFare()
    {
        var journey = await CreateJourneyAsync();

        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        var journeyDate = FindDateIn2040(DayOfWeek.Sunday);

        var request = CreateFareRequest(journey, journeyDate);

        var response = await SendAsync(
            HttpMethod.Post,
            BaseUrl,
            token,
            request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(
            15m,
            json.GetProperty("fareAmount").GetDecimal());

        Assert.Equal(
            "Sunday/Holiday",
            json.GetProperty("fareCategory").GetString());
    }

    [Fact]
    public async Task CalculateFare_WithNationalHoliday_ReturnsHolidayFare()
    {
        var journey = await CreateJourneyAsync();

        var holidayDate = FindDateIn2040(DayOfWeek.Wednesday);

        await CreateHolidayRecordAsync(holidayDate);

        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        var request = CreateFareRequest(journey, holidayDate);

        var response = await SendAsync(
            HttpMethod.Post,
            BaseUrl,
            token,
            request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(
            15m,
            json.GetProperty("fareAmount").GetDecimal());

        Assert.Equal(
            "Sunday/Holiday",
            json.GetProperty("fareCategory").GetString());
    }

    [Fact]
    public async Task CalculateFare_WithOperatorToken_ReturnsOk()
    {
        var journey = await CreateJourneyAsync();

        var token = await CreateUserAndGetAccessTokenAsync("Operator");

        var request = CreateFareRequest(
            journey,
            FindDateIn2040(DayOfWeek.Monday));

        var response = await SendAsync(
            HttpMethod.Post,
            BaseUrl,
            token,
            request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task CalculateFare_WithoutToken_ReturnsUnauthorized()
    {
        var journey = await CreateJourneyAsync();

        var request = CreateFareRequest(
            journey,
            FindDateIn2040(DayOfWeek.Monday));

        var response = await SendAsync(
            HttpMethod.Post,
            BaseUrl,
            body: request);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task CalculateFare_WithSameOriginAndDestination_ReturnsBadRequest()
    {
        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        var request = new
        {
            OriginStationId = 1,
            DestinationStationId = 1,
            JourneyDate = FindDateIn2040(DayOfWeek.Monday),
            FareProduct = "Standard"
        };

        var response = await SendAsync(
            HttpMethod.Post,
            BaseUrl,
            token,
            request);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task CalculateFare_WithInvalidStationId_ReturnsBadRequest()
    {
        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        var request = new
        {
            OriginStationId = 0,
            DestinationStationId = 2,
            JourneyDate = FindDateIn2040(DayOfWeek.Monday),
            FareProduct = "Standard"
        };

        var response = await SendAsync(
            HttpMethod.Post,
            BaseUrl,
            token,
            request);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task CalculateFare_WithDisconnectedStations_ReturnsNotFound()
    {
        var stations = await CreateStationsAsync();

        var journey = new JourneyData(
            stations.OriginStationId,
            stations.DestinationStationId,
            0,
            0,
            $"Test-{Guid.NewGuid():N}"[..17]);

        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        var request = CreateFareRequest(
            journey,
            FindDateIn2040(DayOfWeek.Monday));

        var response = await SendAsync(
            HttpMethod.Post,
            BaseUrl,
            token,
            request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task CalculateFare_WithUnknownFareProduct_ReturnsNotFound()
    {
        var stations = await CreateStationsAsync();

        await CreateRouteAsync(
            stations.OriginStationId,
            stations.DestinationStationId,
            2.5m);

        var journey = new JourneyData(
            stations.OriginStationId,
            stations.DestinationStationId,
            0,
            0,
            $"Missing-{Guid.NewGuid():N}"[..17]);

        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        var request = CreateFareRequest(
            journey,
            FindDateIn2040(DayOfWeek.Monday));

        var response = await SendAsync(
            HttpMethod.Post,
            BaseUrl,
            token,
            request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task CalculateFare_WithIncompleteFareSlabs_ReturnsNotFound()
    {
        var stations = await CreateStationsAsync();

        await CreateRouteAsync(
            stations.OriginStationId,
            stations.DestinationStationId,
            2.5m);

        var policy = await CreatePolicyAsync();

        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        var request = new
        {
            OriginStationId = stations.OriginStationId,
            DestinationStationId = stations.DestinationStationId,
            JourneyDate = FindDateIn2040(DayOfWeek.Monday),
            FareProduct = policy.FareProduct
        };

        var response = await SendAsync(
            HttpMethod.Post,
            BaseUrl,
            token,
            request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task CalculateFare_WithMissingFareProduct_ReturnsBadRequest()
    {
        var stations = await CreateStationsAsync();

        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        var request = new
        {
            OriginStationId = stations.OriginStationId,
            DestinationStationId = stations.DestinationStationId,
            JourneyDate = FindDateIn2040(DayOfWeek.Monday),
            FareProduct = ""
        };

        var response = await SendAsync(
            HttpMethod.Post,
            BaseUrl,
            token,
            request);

        Assert.Equal(
            HttpStatusCode.BadRequest,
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

        var slabs = await CreateCompleteFareSlabsAsync(policy.Id);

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
        using var scope = _fixture.Factory.Services.CreateScope();

        var db = scope.ServiceProvider.GetRequiredService<MTMSDbContext>();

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
        using var scope = _fixture.Factory.Services.CreateScope();

        var db = scope.ServiceProvider.GetRequiredService<MTMSDbContext>();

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
        using var scope = _fixture.Factory.Services.CreateScope();

        var db = scope.ServiceProvider.GetRequiredService<MTMSDbContext>();

        var policy = new FarePolicy
        {
            PolicyName = $"Fare Test Policy {Guid.NewGuid():N}",
            FareProduct = $"Test-{Guid.NewGuid():N}"[..17],
            EffectiveFrom = new DateTime(2040, 1, 1),
            EffectiveTo = new DateTime(2040, 12, 31),
            IsActive = true
        };

        db.FarePolicies.Add(policy);

        await db.SaveChangesAsync();

        return policy;
    }

    private async Task<(int FirstSlabId, int SecondSlabId)>
        CreateCompleteFareSlabsAsync(int farePolicyId)
    {
        using var scope = _fixture.Factory.Services.CreateScope();

        var db = scope.ServiceProvider.GetRequiredService<MTMSDbContext>();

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

    private async Task CreateHolidayRecordAsync(DateTime holidayDate)
    {
        using var scope = _fixture.Factory.Services.CreateScope();

        var db = scope.ServiceProvider.GetRequiredService<MTMSDbContext>();

        var holiday = new HolidayCalendarEntity
        {
            HolidayName = $"Integration Holiday {Guid.NewGuid():N}",
            HolidayDate = holidayDate,
            HolidayType = "National",
            IsActive = true
        };

        db.HolidayCalendars.Add(holiday);

        await db.SaveChangesAsync();
    }

    private static DateTime FindDateIn2040(DayOfWeek dayOfWeek)
    {
        var date = new DateTime(2040, 1, 1);

        while (date.DayOfWeek != dayOfWeek)
        {
            date = date.AddDays(1);
        }

        return date;
    }

    private static object CreateFareRequest(
        JourneyData journey,
        DateTime journeyDate)
    {
        return new
        {
            OriginStationId = journey.OriginStationId,
            DestinationStationId = journey.DestinationStationId,
            JourneyDate = journeyDate,
            FareProduct = journey.FareProduct
        };
    }

    private async Task<string> CreateUserAndGetAccessTokenAsync(
        string role)
    {
        var email = $"farecalc-{Guid.NewGuid():N}@example.com";

        using (var scope = _fixture.Factory.Services.CreateScope())
        {
            var userManager =
                scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

            var roleManager =
                scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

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
                FullName = "Fare Calculation Integration Test",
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

        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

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

    private sealed record JourneyData(
        int OriginStationId,
        int DestinationStationId,
        int PolicyId,
        int FirstSlabId,
        string FareProduct);
}
