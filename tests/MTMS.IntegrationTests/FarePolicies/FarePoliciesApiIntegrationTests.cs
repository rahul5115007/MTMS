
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

namespace MTMS.IntegrationTests.FarePolicies;

public class FarePoliciesApiIntegrationTests
    : IClassFixture<MTMSApiTestFixture>
{
    private readonly MTMSApiTestFixture _fixture;

    private const string TestPassword = "Api@Test123!";
    private const string BaseUrl = "/api/v1/fare-policies";

    public FarePoliciesApiIntegrationTests(
        MTMSApiTestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task GetAllPolicies_WithOperatorToken_ReturnsOk()
    {
        var token = await CreateUserAndGetAccessTokenAsync("Operator");

        var response = await SendAsync(
            HttpMethod.Get, BaseUrl, token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task GetPolicyById_WithExistingPolicy_ReturnsOk()
    {
        var policy = await CreatePolicyRecordAsync();
        var token = await CreateUserAndGetAccessTokenAsync("Operator");

        var response = await SendAsync(
            HttpMethod.Get,
            $"{BaseUrl}/{policy.Id}",
            token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(policy.Id, json.GetProperty("id").GetInt32());
        Assert.Equal(policy.PolicyName, json.GetProperty("policyName").GetString());
        Assert.Equal(policy.FareProduct, json.GetProperty("fareProduct").GetString());
    }

    [Fact]
    public async Task GetPolicyById_WithUnknownId_ReturnsNotFound()
    {
        var token = await CreateUserAndGetAccessTokenAsync("Operator");

        var response = await SendAsync(
            HttpMethod.Get,
            $"{BaseUrl}/2147483647",
            token);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task CreatePolicy_WithValidData_ReturnsCreated()
    {
        var token = await CreateUserAndGetAccessTokenAsync("Admin");
        var fareProduct = NewFareProduct();

        var request = new
        {
            PolicyName = $"Test Policy {Guid.NewGuid():N}",
            FareProduct = fareProduct,
            EffectiveFrom = new DateTime(2040, 1, 1),
            EffectiveTo = new DateTime(2040, 12, 31),
            IsActive = true
        };

        var response = await SendAsync(
            HttpMethod.Post, BaseUrl, token, request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        var id = json.GetProperty("id").GetInt32();

        using var scope = _fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<MTMSDbContext>();

        var savedPolicy = await db.FarePolicies
            .AsNoTracking()
            .SingleAsync(x => x.Id == id);

        Assert.Equal(fareProduct, savedPolicy.FareProduct);
        Assert.True(savedPolicy.IsActive);
    }

    [Fact]
    public async Task CreatePolicy_WithOverlappingActivePolicy_ReturnsConflict()
    {
        var existing = await CreatePolicyRecordAsync();
        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        var request = new
        {
            PolicyName = $"Overlapping Policy {Guid.NewGuid():N}",
            FareProduct = existing.FareProduct,
            EffectiveFrom = existing.EffectiveFrom,
            EffectiveTo = existing.EffectiveTo,
            IsActive = true
        };

        var response = await SendAsync(
            HttpMethod.Post, BaseUrl, token, request);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task CreatePolicy_WithMissingPolicyName_ReturnsBadRequest()
    {
        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        var request = new
        {
            PolicyName = "",
            FareProduct = NewFareProduct(),
            EffectiveFrom = new DateTime(2040, 1, 1),
            EffectiveTo = new DateTime(2040, 12, 31),
            IsActive = true
        };

        var response = await SendAsync(
            HttpMethod.Post, BaseUrl, token, request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task UpdatePolicy_WithValidData_ReturnsNoContent()
    {
        var policy = await CreatePolicyRecordAsync();
        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        var updatedName = $"Updated Policy {Guid.NewGuid():N}";

        var request = new
        {
            PolicyName = updatedName,
            FareProduct = policy.FareProduct,
            EffectiveFrom = policy.EffectiveFrom,
            EffectiveTo = policy.EffectiveTo,
            IsActive = true
        };

        var response = await SendAsync(
            HttpMethod.Put,
            $"{BaseUrl}/{policy.Id}",
            token,
            request);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        using var scope = _fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<MTMSDbContext>();

        var updatedPolicy = await db.FarePolicies
            .AsNoTracking()
            .SingleAsync(x => x.Id == policy.Id);

        Assert.Equal(updatedName, updatedPolicy.PolicyName);
    }

    [Fact]
    public async Task UpdatePolicy_WithUnknownId_ReturnsNotFound()
    {
        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        var request = new
        {
            PolicyName = "Unknown Policy",
            FareProduct = NewFareProduct(),
            EffectiveFrom = new DateTime(2040, 1, 1),
            EffectiveTo = new DateTime(2040, 12, 31),
            IsActive = true
        };

        var response = await SendAsync(
            HttpMethod.Put,
            $"{BaseUrl}/2147483647",
            token,
            request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task UpdatePolicy_WithOverlappingActivePolicy_ReturnsConflict()
    {
        var fareProduct = NewFareProduct();

        var firstPolicy = await CreatePolicyRecordAsync(
            fareProduct,
            new DateTime(2040, 1, 1),
            new DateTime(2040, 6, 30));

        var secondPolicy = await CreatePolicyRecordAsync(
            fareProduct,
            new DateTime(2040, 7, 1),
            new DateTime(2040, 12, 31));

        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        var request = new
        {
            PolicyName = secondPolicy.PolicyName,
            FareProduct = fareProduct,
            EffectiveFrom = new DateTime(2040, 3, 1),
            EffectiveTo = new DateTime(2040, 5, 31),
            IsActive = true
        };

        var response = await SendAsync(
            HttpMethod.Put,
            $"{BaseUrl}/{secondPolicy.Id}",
            token,
            request);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task DeactivatePolicy_WithExistingPolicy_ReturnsNoContent()
    {
        var policy = await CreatePolicyRecordAsync();
        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        var response = await SendAsync(
            HttpMethod.Delete,
            $"{BaseUrl}/{policy.Id}",
            token);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        using var scope = _fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<MTMSDbContext>();

        var savedPolicy = await db.FarePolicies
            .AsNoTracking()
            .SingleAsync(x => x.Id == policy.Id);

        Assert.False(savedPolicy.IsActive);
    }

    [Fact]
    public async Task DeactivatePolicy_WithUnknownId_ReturnsNotFound()
    {
        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        var response = await SendAsync(
            HttpMethod.Delete,
            $"{BaseUrl}/2147483647",
            token);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetPolicies_WithoutToken_ReturnsUnauthorized()
    {
        var response = await SendAsync(
            HttpMethod.Get, BaseUrl);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Operator_CanReadPolicies()
    {
        var token = await CreateUserAndGetAccessTokenAsync("Operator");

        var response = await SendAsync(
            HttpMethod.Get, BaseUrl, token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Operator_CannotCreatePolicy()
    {
        var token = await CreateUserAndGetAccessTokenAsync("Operator");

        var request = new
        {
            PolicyName = "Operator Policy",
            FareProduct = NewFareProduct(),
            EffectiveFrom = new DateTime(2040, 1, 1),
            EffectiveTo = new DateTime(2040, 12, 31),
            IsActive = true
        };

        var response = await SendAsync(
            HttpMethod.Post, BaseUrl, token, request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Operator_CannotUpdatePolicy()
    {
        var policy = await CreatePolicyRecordAsync();
        var token = await CreateUserAndGetAccessTokenAsync("Operator");

        var request = new
        {
            PolicyName = "Operator Updated Policy",
            FareProduct = policy.FareProduct,
            EffectiveFrom = policy.EffectiveFrom,
            EffectiveTo = policy.EffectiveTo,
            IsActive = true
        };

        var response = await SendAsync(
            HttpMethod.Put,
            $"{BaseUrl}/{policy.Id}",
            token,
            request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Operator_CannotDeactivatePolicy()
    {
        var policy = await CreatePolicyRecordAsync();
        var token = await CreateUserAndGetAccessTokenAsync("Operator");

        var response = await SendAsync(
            HttpMethod.Delete,
            $"{BaseUrl}/{policy.Id}",
            token);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    private async Task<FarePolicy> CreatePolicyRecordAsync(
        string? fareProduct = null,
        DateTime? effectiveFrom = null,
        DateTime? effectiveTo = null,
        bool isActive = true)
    {
        using var scope = _fixture.Factory.Services.CreateScope();

        var db = scope.ServiceProvider.GetRequiredService<MTMSDbContext>();

        var policy = new FarePolicy
        {
            PolicyName = $"Integration Test Policy {Guid.NewGuid():N}",
            FareProduct = fareProduct ?? NewFareProduct(),
            EffectiveFrom = effectiveFrom ?? new DateTime(2040, 1, 1),
            EffectiveTo = effectiveTo ?? new DateTime(2040, 12, 31),
            IsActive = isActive
        };

        db.FarePolicies.Add(policy);
        await db.SaveChangesAsync();

        return policy;
    }

    private async Task<string> CreateUserAndGetAccessTokenAsync(
        string role)
    {
        var email = $"farepolicy-{Guid.NewGuid():N}@example.com";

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
                    string.Join(", ", roleResult.Errors.Select(x => x.Description)));
            }

            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FullName = "Fare Policy Integration Test",
                IsActive = true
            };

            var createResult = await userManager.CreateAsync(
                user, TestPassword);

            Assert.True(
                createResult.Succeeded,
                string.Join(", ", createResult.Errors.Select(x => x.Description)));

            var roleResultForUser = await userManager.AddToRoleAsync(
                user, role);

            Assert.True(
                roleResultForUser.Succeeded,
                string.Join(", ", roleResultForUser.Errors.Select(x => x.Description)));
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

    private static string NewFareProduct()
    {
        return $"Test-{Guid.NewGuid():N}"[..17];
    }
}
