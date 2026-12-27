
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

namespace MTMS.IntegrationTests.GateValidation;

public class GateValidationApiIntegrationTests
    : IClassFixture<MTMSApiTestFixture>
{
    private readonly MTMSApiTestFixture _fixture;

    private const string TestPassword = "Api@Test123!";
    private const string Endpoint = "/api/v1/gate-validation/validate";

    public GateValidationApiIntegrationTests(
        MTMSApiTestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task ValidateToken_WithValidToken_ReturnsSuccess()
    {
        var testData = await CreateTestTokenAsync();

        var accessToken =
            await CreateUserAndGetAccessTokenAsync("Admin");

        var response = await ValidateAsync(
            testData.TokenNumber,
            testData.OriginStationId,
            accessToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var json =
            await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.True(json.GetProperty("isSuccessful").GetBoolean());

        Assert.Equal(
            "Token accepted. Gate opened successfully.",
            json.GetProperty("message").GetString());

        using var scope = _fixture.Factory.Services.CreateScope();

        var db = scope.ServiceProvider
            .GetRequiredService<MTMSDbContext>();

        var token = await db.TokenTransactions
            .FirstAsync(t => t.TokenNumber == testData.TokenNumber);

        Assert.Equal("Used", token.Status);
        Assert.NotNull(token.UsedAt);

        var log = await db.GateValidationLogs
            .FirstOrDefaultAsync(
                x => x.TokenNumber == testData.TokenNumber);

        Assert.NotNull(log);
        Assert.True(log.IsSuccessful);
    }

    [Fact]
    public async Task ValidateToken_WithAlreadyUsedToken_ReturnsDenied()
    {
        var testData = await CreateTestTokenAsync();

        var accessToken =
            await CreateUserAndGetAccessTokenAsync("Admin");

        var firstResponse = await ValidateAsync(
            testData.TokenNumber,
            testData.OriginStationId,
            accessToken);

        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);

        var secondResponse = await ValidateAsync(
            testData.TokenNumber,
            testData.OriginStationId,
            accessToken);

        Assert.Equal(HttpStatusCode.OK, secondResponse.StatusCode);

        var json =
            await secondResponse.Content.ReadFromJsonAsync<JsonElement>();

        Assert.False(json.GetProperty("isSuccessful").GetBoolean());
    }

    [Fact]
    public async Task ValidateToken_WithWrongStation_ReturnsDenied()
    {
        var testData = await CreateTestTokenAsync();

        var accessToken =
            await CreateUserAndGetAccessTokenAsync("Admin");

        var response = await ValidateAsync(
            testData.TokenNumber,
            testData.DestinationStationId,
            accessToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var json =
            await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.False(json.GetProperty("isSuccessful").GetBoolean());

        using var scope = _fixture.Factory.Services.CreateScope();

        var db = scope.ServiceProvider
            .GetRequiredService<MTMSDbContext>();

        var token = await db.TokenTransactions
            .FirstAsync(t => t.TokenNumber == testData.TokenNumber);

        Assert.Equal("Issued", token.Status);
    }

    [Fact]
    public async Task ValidateToken_WithUnknownToken_ReturnsDenied()
    {
        var accessToken =
            await CreateUserAndGetAccessTokenAsync("Admin");

        var testData = await CreateTestTokenAsync();

        var response = await ValidateAsync(
            $"INVALID-{Guid.NewGuid():N}",
            testData.OriginStationId,
            accessToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var json =
            await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.False(json.GetProperty("isSuccessful").GetBoolean());
    }

    [Fact]
    public async Task ValidateToken_WithInvalidStation_ReturnsDenied()
    {
        var testData = await CreateTestTokenAsync();

        var accessToken =
            await CreateUserAndGetAccessTokenAsync("Admin");

        var response = await ValidateAsync(
            testData.TokenNumber,
            999999,
            accessToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var json =
            await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.False(json.GetProperty("isSuccessful").GetBoolean());
    }

    [Fact]
    public async Task ValidateToken_WithInactiveStation_ReturnsDenied()
    {
        var testData = await CreateTestTokenAsync(
            originStationActive: false);

        var accessToken =
            await CreateUserAndGetAccessTokenAsync("Admin");

        var response = await ValidateAsync(
            testData.TokenNumber,
            testData.OriginStationId,
            accessToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var json =
            await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.False(json.GetProperty("isSuccessful").GetBoolean());
    }

    [Fact]
    public async Task ValidateToken_WithEmptyTokenNumber_ReturnsBadRequest()
    {
        var testData = await CreateTestTokenAsync();

        var accessToken =
            await CreateUserAndGetAccessTokenAsync("Admin");

        var response = await ValidateAsync(
            "",
            testData.OriginStationId,
            accessToken);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task ValidateToken_WithoutAccessToken_ReturnsUnauthorized()
    {
        var testData = await CreateTestTokenAsync();

        var response = await ValidateAsync(
            testData.TokenNumber,
            testData.OriginStationId);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task ValidateToken_WithOperatorToken_ReturnsSuccess()
    {
        var testData = await CreateTestTokenAsync();

        var accessToken =
            await CreateUserAndGetAccessTokenAsync("Operator");

        var response = await ValidateAsync(
            testData.TokenNumber,
            testData.OriginStationId,
            accessToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var json =
            await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.True(json.GetProperty("isSuccessful").GetBoolean());
    }

    private async Task<TestTokenData> CreateTestTokenAsync(
        bool originStationActive = true)
    {
        using var scope = _fixture.Factory.Services.CreateScope();

        var db = scope.ServiceProvider
            .GetRequiredService<MTMSDbContext>();

        var uniqueId = Guid.NewGuid().ToString("N");

        var origin = new Station
        {
            StationCode = $"O{uniqueId[..8]}",
            StationName = $"Origin {uniqueId[..8]}",
            IsActive = originStationActive
        };

        var destination = new Station
        {
            StationCode = $"D{uniqueId[..8]}",
            StationName = $"Destination {uniqueId[..8]}",
            IsActive = true
        };

        db.Stations.AddRange(origin, destination);

        var policy = new FarePolicy
        {
            PolicyName = $"Gate Test Policy {uniqueId[..8]}",
            FareProduct = "Standard",
            EffectiveFrom = DateTime.Today,
            EffectiveTo = DateTime.Today,
            IsActive = true
        };

        db.FarePolicies.Add(policy);

        await db.SaveChangesAsync();

        var slab = new FareSlab
        {
            FarePolicyId = policy.Id,
            MinimumDistanceKm = 0,
            MaximumDistanceKm = null,
            WeekdayFare = 20,
            SundayHolidayFare = 15
        };

        db.FareSlabs.Add(slab);

        await db.SaveChangesAsync();

        var tokenNumber = $"MTM-{uniqueId}";

        var token = new TokenTransaction
        {
            TokenNumber = tokenNumber,
            OriginStationId = origin.Id,
            OriginStationName = origin.StationName,
            DestinationStationId = destination.Id,
            DestinationStationName = destination.StationName,
            DistanceKm = 2.5m,
            FareAmount = 20,
            FareProduct = "Standard",
            FarePolicyId = policy.Id,
            PolicyName = policy.PolicyName,
            FareSlabId = slab.Id,
            JourneyDate = DateTime.Today,
            IssuedAt = DateTime.Now,
            PaymentMethod = "Cash",
            Status = "Issued"
        };

        db.TokenTransactions.Add(token);

        await db.SaveChangesAsync();

        return new TestTokenData(
            tokenNumber,
            origin.Id,
            destination.Id);
    }

    private async Task<string> CreateUserAndGetAccessTokenAsync(
        string role)
    {
        var email = $"gate-{Guid.NewGuid():N}@example.com";

        using (var scope = _fixture.Factory.Services.CreateScope())
        {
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

            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FullName = "Gate Validation Test",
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

    private async Task<HttpResponseMessage> ValidateAsync(
        string tokenNumber,
        int gateStationId,
        string? accessToken = null)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            Endpoint);

        if (!string.IsNullOrWhiteSpace(accessToken))
        {
            request.Headers.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer",
                    accessToken);
        }

        request.Content = JsonContent.Create(new
        {
            TokenNumber = tokenNumber,
            GateStationId = gateStationId
        });

        return await _fixture.Client.SendAsync(request);
    }

    private sealed record TestTokenData(
        string TokenNumber,
        int OriginStationId,
        int DestinationStationId);
}
