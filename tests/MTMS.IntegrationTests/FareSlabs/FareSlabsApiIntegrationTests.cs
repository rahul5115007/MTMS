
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

namespace MTMS.IntegrationTests.FareSlabs;

public class FareSlabsApiIntegrationTests
    : IClassFixture<MTMSApiTestFixture>
{
    private readonly MTMSApiTestFixture _fixture;

    private const string TestPassword = "Api@Test123!";
    private const string BaseUrl = "/api/v1/fare-slabs";

    public FareSlabsApiIntegrationTests(MTMSApiTestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task GetSlabsByPolicy_WithExistingPolicy_ReturnsOk()
    {
        var policy = await CreatePolicyRecordAsync();
        await CreateSlabRecordAsync(policy.Id);

        var token = await CreateUserAndGetAccessTokenAsync("Operator");

        var response = await SendAsync(
            HttpMethod.Get,
            $"{BaseUrl}/policy/{policy.Id}",
            token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.True(json.GetArrayLength() >= 1);
    }

    [Fact]
    public async Task GetSlabById_WithExistingSlab_ReturnsOk()
    {
        var policy = await CreatePolicyRecordAsync();
        var slab = await CreateSlabRecordAsync(policy.Id);

        var token = await CreateUserAndGetAccessTokenAsync("Operator");

        var response = await SendAsync(
            HttpMethod.Get,
            $"{BaseUrl}/{slab.Id}",
            token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(slab.Id, json.GetProperty("id").GetInt32());
        Assert.Equal(
            policy.Id,
            json.GetProperty("farePolicyId").GetInt32());
    }

    [Fact]
    public async Task GetSlabById_WithUnknownId_ReturnsNotFound()
    {
        var token = await CreateUserAndGetAccessTokenAsync("Operator");

        var response = await SendAsync(
            HttpMethod.Get,
            $"{BaseUrl}/2147483647",
            token);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task CreateSlab_WithValidData_ReturnsCreated()
    {
        var policy = await CreatePolicyRecordAsync();

        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        var request = new
        {
            FarePolicyId = policy.Id,
            MinimumDistanceKm = 0m,
            MaximumDistanceKm = 2m,
            WeekdayFare = 11m,
            SundayHolidayFare = 10m
        };

        var response = await SendAsync(
            HttpMethod.Post,
            BaseUrl,
            token,
            request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();

        var slabId = json.GetProperty("id").GetInt32();

        using var scope = _fixture.Factory.Services.CreateScope();

        var db = scope.ServiceProvider.GetRequiredService<MTMSDbContext>();

        var savedSlab = await db.FareSlabs
            .AsNoTracking()
            .SingleAsync(x => x.Id == slabId);

        Assert.Equal(policy.Id, savedSlab.FarePolicyId);
        Assert.Equal(11m, savedSlab.WeekdayFare);
        Assert.Equal(10m, savedSlab.SundayHolidayFare);
    }

    [Fact]
    public async Task CreateSlab_WithOverlappingRange_ReturnsConflict()
    {
        var policy = await CreatePolicyRecordAsync();

        await CreateSlabRecordAsync(
            policy.Id, 0m, 5m);

        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        var request = new
        {
            FarePolicyId = policy.Id,
            MinimumDistanceKm = 4m,
            MaximumDistanceKm = 8m,
            WeekdayFare = 30m,
            SundayHolidayFare = 25m
        };

        var response = await SendAsync(
            HttpMethod.Post,
            BaseUrl,
            token,
            request);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task CreateSlab_WithUnknownPolicy_ReturnsConflict()
    {
        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        var request = new
        {
            FarePolicyId = 2147483647,
            MinimumDistanceKm = 0m,
            MaximumDistanceKm = 2m,
            WeekdayFare = 11m,
            SundayHolidayFare = 10m
        };

        var response = await SendAsync(
            HttpMethod.Post,
            BaseUrl,
            token,
            request);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task CreateSlab_WithInvalidFare_ReturnsBadRequest()
    {
        var policy = await CreatePolicyRecordAsync();

        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        var request = new
        {
            FarePolicyId = policy.Id,
            MinimumDistanceKm = 0m,
            MaximumDistanceKm = 2m,
            WeekdayFare = 10001m,
            SundayHolidayFare = 10m
        };

        var response = await SendAsync(
            HttpMethod.Post,
            BaseUrl,
            token,
            request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CreateSlab_WithInvalidDistanceRange_ReturnsConflict()
    {
        var policy = await CreatePolicyRecordAsync();

        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        var request = new
        {
            FarePolicyId = policy.Id,
            MinimumDistanceKm = 5m,
            MaximumDistanceKm = 3m,
            WeekdayFare = 30m,
            SundayHolidayFare = 25m
        };

        var response = await SendAsync(
            HttpMethod.Post,
            BaseUrl,
            token,
            request);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task UpdateSlab_WithValidData_ReturnsNoContent()
    {
        var policy = await CreatePolicyRecordAsync();

        var slab = await CreateSlabRecordAsync(
            policy.Id, 0m, 5m);

        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        var request = new
        {
            MinimumDistanceKm = 0m,
            MaximumDistanceKm = 4m,
            WeekdayFare = 15m,
            SundayHolidayFare = 12m
        };

        var response = await SendAsync(
            HttpMethod.Put,
            $"{BaseUrl}/{slab.Id}",
            token,
            request);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        using var scope = _fixture.Factory.Services.CreateScope();

        var db = scope.ServiceProvider.GetRequiredService<MTMSDbContext>();

        var updatedSlab = await db.FareSlabs
            .AsNoTracking()
            .SingleAsync(x => x.Id == slab.Id);

        Assert.Equal(4m, updatedSlab.MaximumDistanceKm);
        Assert.Equal(15m, updatedSlab.WeekdayFare);
        Assert.Equal(12m, updatedSlab.SundayHolidayFare);
    }

    [Fact]
    public async Task UpdateSlab_WithUnknownId_ReturnsNotFound()
    {
        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        var request = new
        {
            MinimumDistanceKm = 0m,
            MaximumDistanceKm = 5m,
            WeekdayFare = 20m,
            SundayHolidayFare = 18m
        };

        var response = await SendAsync(
            HttpMethod.Put,
            $"{BaseUrl}/2147483647",
            token,
            request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task UpdateSlab_WithOverlappingRange_ReturnsConflict()
    {
        var policy = await CreatePolicyRecordAsync();

        await CreateSlabRecordAsync(
            policy.Id, 0m, 5m);

        var secondSlab = await CreateSlabRecordAsync(
            policy.Id, 5m, 10m);

        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        var request = new
        {
            MinimumDistanceKm = 3m,
            MaximumDistanceKm = 8m,
            WeekdayFare = 30m,
            SundayHolidayFare = 25m
        };

        var response = await SendAsync(
            HttpMethod.Put,
            $"{BaseUrl}/{secondSlab.Id}",
            token,
            request);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task DeleteSlab_WithExistingSlab_ReturnsNoContent()
    {
        var policy = await CreatePolicyRecordAsync();

        var slab = await CreateSlabRecordAsync(policy.Id);

        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        var response = await SendAsync(
            HttpMethod.Delete,
            $"{BaseUrl}/{slab.Id}",
            token);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        using var scope = _fixture.Factory.Services.CreateScope();

        var db = scope.ServiceProvider.GetRequiredService<MTMSDbContext>();

        var deletedSlab = await db.FareSlabs
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == slab.Id);

        Assert.Null(deletedSlab);
    }

    [Fact]
    public async Task DeleteSlab_WithUnknownId_ReturnsNotFound()
    {
        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        var response = await SendAsync(
            HttpMethod.Delete,
            $"{BaseUrl}/2147483647",
            token);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetSlabs_WithoutToken_ReturnsUnauthorized()
    {
        var response = await SendAsync(
            HttpMethod.Get,
            $"{BaseUrl}/policy/1");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task Operator_CanReadSlabs()
    {
        var policy = await CreatePolicyRecordAsync();

        var token = await CreateUserAndGetAccessTokenAsync("Operator");

        var response = await SendAsync(
            HttpMethod.Get,
            $"{BaseUrl}/policy/{policy.Id}",
            token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Operator_CannotCreateSlab()
    {
        var policy = await CreatePolicyRecordAsync();

        var token = await CreateUserAndGetAccessTokenAsync("Operator");

        var request = new
        {
            FarePolicyId = policy.Id,
            MinimumDistanceKm = 0m,
            MaximumDistanceKm = 2m,
            WeekdayFare = 11m,
            SundayHolidayFare = 10m
        };

        var response = await SendAsync(
            HttpMethod.Post,
            BaseUrl,
            token,
            request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Operator_CannotUpdateSlab()
    {
        var policy = await CreatePolicyRecordAsync();

        var slab = await CreateSlabRecordAsync(policy.Id);

        var token = await CreateUserAndGetAccessTokenAsync("Operator");

        var request = new
        {
            MinimumDistanceKm = 0m,
            MaximumDistanceKm = 4m,
            WeekdayFare = 15m,
            SundayHolidayFare = 12m
        };

        var response = await SendAsync(
            HttpMethod.Put,
            $"{BaseUrl}/{slab.Id}",
            token,
            request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Operator_CannotDeleteSlab()
    {
        var policy = await CreatePolicyRecordAsync();

        var slab = await CreateSlabRecordAsync(policy.Id);

        var token = await CreateUserAndGetAccessTokenAsync("Operator");

        var response = await SendAsync(
            HttpMethod.Delete,
            $"{BaseUrl}/{slab.Id}",
            token);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    private async Task<FarePolicy> CreatePolicyRecordAsync()
    {
        using var scope = _fixture.Factory.Services.CreateScope();

        var db = scope.ServiceProvider.GetRequiredService<MTMSDbContext>();

        var policy = new FarePolicy
        {
            PolicyName = $"Integration Policy {Guid.NewGuid():N}",
            FareProduct = $"Test-{Guid.NewGuid():N}"[..17],
            EffectiveFrom = new DateTime(2040, 1, 1),
            EffectiveTo = new DateTime(2040, 12, 31),
            IsActive = true
        };

        db.FarePolicies.Add(policy);

        await db.SaveChangesAsync();

        return policy;
    }

    private async Task<FareSlab> CreateSlabRecordAsync(
        int farePolicyId,
        decimal minimumDistance = 0m,
        decimal? maximumDistance = 5m)
    {
        using var scope = _fixture.Factory.Services.CreateScope();

        var db = scope.ServiceProvider.GetRequiredService<MTMSDbContext>();

        var slab = new FareSlab
        {
            FarePolicyId = farePolicyId,
            MinimumDistanceKm = minimumDistance,
            MaximumDistanceKm = maximumDistance,
            WeekdayFare = 20m,
            SundayHolidayFare = 18m
        };

        db.FareSlabs.Add(slab);

        await db.SaveChangesAsync();

        return slab;
    }

    private async Task<string> CreateUserAndGetAccessTokenAsync(
        string role)
    {
        var email = $"fareslab-{Guid.NewGuid():N}@example.com";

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
                FullName = "Fare Slab Integration Test",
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
}
