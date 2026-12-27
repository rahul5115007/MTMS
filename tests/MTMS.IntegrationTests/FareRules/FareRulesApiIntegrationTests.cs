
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

namespace MTMS.IntegrationTests.FareRules;

public class FareRulesApiIntegrationTests
    : IClassFixture<MTMSApiTestFixture>
{
    private readonly MTMSApiTestFixture _fixture;

    private const string TestPassword = "Api@Test123!";
    private const string BaseUrl = "/api/v1/fare-rules";

    public FareRulesApiIntegrationTests(MTMSApiTestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task GetRulesByPolicy_WithExistingRules_ReturnsOk()
    {
        var policy = await CreatePolicyRecordAsync();
        await CreateRuleRecordAsync(policy.Id);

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
    public async Task GetRuleById_WithExistingRule_ReturnsOk()
    {
        var policy = await CreatePolicyRecordAsync();
        var rule = await CreateRuleRecordAsync(policy.Id);

        var token = await CreateUserAndGetAccessTokenAsync("Operator");

        var response = await SendAsync(
            HttpMethod.Get,
            $"{BaseUrl}/{rule.Id}",
            token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(rule.Id, json.GetProperty("id").GetInt32());
        Assert.Equal(
            policy.Id,
            json.GetProperty("farePolicyId").GetInt32());
        Assert.Equal(
            rule.RuleCode,
            json.GetProperty("ruleCode").GetString());
    }

    [Fact]
    public async Task GetRuleById_WithUnknownId_ReturnsNotFound()
    {
        var token = await CreateUserAndGetAccessTokenAsync("Operator");

        var response = await SendAsync(
            HttpMethod.Get,
            $"{BaseUrl}/2147483647",
            token);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task CreateRule_WithValidData_ReturnsCreated()
    {
        var policy = await CreatePolicyRecordAsync();

        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        var request = new
        {
            FarePolicyId = policy.Id,
            RuleCode = $"MAX_{Guid.NewGuid():N}"[..12],
            RuleName = "Maximum Fare",
            Description = "Maximum permitted fare amount",
            RuleValue = 100m,
            RuleUnit = "INR",
            IsActive = true
        };

        var response = await SendAsync(
            HttpMethod.Post,
            BaseUrl,
            token,
            request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();

        var ruleId = json.GetProperty("id").GetInt32();

        using var scope = _fixture.Factory.Services.CreateScope();

        var db = scope.ServiceProvider.GetRequiredService<MTMSDbContext>();

        var savedRule = await db.FareRules
            .AsNoTracking()
            .SingleAsync(x => x.Id == ruleId);

        Assert.Equal(policy.Id, savedRule.FarePolicyId);
        Assert.Equal(request.RuleCode, savedRule.RuleCode);
        Assert.Equal(request.RuleName, savedRule.RuleName);
        Assert.Equal(100m, savedRule.RuleValue);
        Assert.Equal("INR", savedRule.RuleUnit);
    }

    [Fact]
    public async Task CreateRule_WithDuplicateCodeInSamePolicy_ReturnsConflict()
    {
        var policy = await CreatePolicyRecordAsync();

        var existingRule = await CreateRuleRecordAsync(policy.Id);

        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        var request = new
        {
            FarePolicyId = policy.Id,
            RuleCode = existingRule.RuleCode,
            RuleName = "Duplicate Rule",
            Description = "Duplicate code test",
            RuleValue = 50m,
            RuleUnit = "INR",
            IsActive = true
        };

        var response = await SendAsync(
            HttpMethod.Post,
            BaseUrl,
            token,
            request);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task CreateRule_WithSameCodeInDifferentPolicy_ReturnsCreated()
    {
        var firstPolicy = await CreatePolicyRecordAsync();
        var secondPolicy = await CreatePolicyRecordAsync();

        var existingRule = await CreateRuleRecordAsync(firstPolicy.Id);

        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        var request = new
        {
            FarePolicyId = secondPolicy.Id,
            RuleCode = existingRule.RuleCode,
            RuleName = "Same Code Different Policy",
            Description = "Rule code uniqueness is policy-specific",
            RuleValue = 75m,
            RuleUnit = "INR",
            IsActive = true
        };

        var response = await SendAsync(
            HttpMethod.Post,
            BaseUrl,
            token,
            request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task CreateRule_WithUnknownPolicy_ReturnsConflict()
    {
        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        var request = new
        {
            FarePolicyId = 2147483647,
            RuleCode = "UNKNOWN_POLICY",
            RuleName = "Unknown Policy Rule",
            Description = "Unknown policy test",
            RuleValue = 50m,
            RuleUnit = "INR",
            IsActive = true
        };

        var response = await SendAsync(
            HttpMethod.Post,
            BaseUrl,
            token,
            request);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task CreateRule_WithMissingRuleCode_ReturnsBadRequest()
    {
        var policy = await CreatePolicyRecordAsync();

        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        var request = new
        {
            FarePolicyId = policy.Id,
            RuleCode = "",
            RuleName = "Missing Code Rule",
            Description = "Missing code validation test",
            RuleValue = 50m,
            RuleUnit = "INR",
            IsActive = true
        };

        var response = await SendAsync(
            HttpMethod.Post,
            BaseUrl,
            token,
            request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CreateRule_WithInvalidRuleValue_ReturnsBadRequest()
    {
        var policy = await CreatePolicyRecordAsync();

        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        var request = new
        {
            FarePolicyId = policy.Id,
            RuleCode = "INVALID_VALUE",
            RuleName = "Invalid Value Rule",
            Description = "Rule value validation test",
            RuleValue = 100001m,
            RuleUnit = "INR",
            IsActive = true
        };

        var response = await SendAsync(
            HttpMethod.Post,
            BaseUrl,
            token,
            request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task UpdateRule_WithValidData_ReturnsNoContent()
    {
        var policy = await CreatePolicyRecordAsync();

        var rule = await CreateRuleRecordAsync(policy.Id);

        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        var request = new
        {
            RuleCode = $"UPDATED_{Guid.NewGuid():N}"[..15],
            RuleName = "Updated Maximum Fare",
            Description = "Updated rule description",
            RuleValue = 150m,
            RuleUnit = "INR",
            IsActive = true
        };

        var response = await SendAsync(
            HttpMethod.Put,
            $"{BaseUrl}/{rule.Id}",
            token,
            request);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        using var scope = _fixture.Factory.Services.CreateScope();

        var db = scope.ServiceProvider.GetRequiredService<MTMSDbContext>();

        var updatedRule = await db.FareRules
            .AsNoTracking()
            .SingleAsync(x => x.Id == rule.Id);

        Assert.Equal(request.RuleCode, updatedRule.RuleCode);
        Assert.Equal(request.RuleName, updatedRule.RuleName);
        Assert.Equal(150m, updatedRule.RuleValue);
        Assert.Equal(policy.Id, updatedRule.FarePolicyId);
    }

    [Fact]
    public async Task UpdateRule_WithUnknownId_ReturnsNotFound()
    {
        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        var request = new
        {
            RuleCode = "UNKNOWN_UPDATE",
            RuleName = "Unknown Update Rule",
            Description = "Unknown ID test",
            RuleValue = 100m,
            RuleUnit = "INR",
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
    public async Task UpdateRule_WithDuplicateCodeInSamePolicy_ReturnsConflict()
    {
        var policy = await CreatePolicyRecordAsync();

        await CreateRuleRecordAsync(
            policy.Id,
            "EXISTING_CODE");

        var secondRule = await CreateRuleRecordAsync(
            policy.Id,
            "SECOND_CODE");

        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        var request = new
        {
            RuleCode = "EXISTING_CODE",
            RuleName = "Updated Duplicate Rule",
            Description = "Duplicate update test",
            RuleValue = 100m,
            RuleUnit = "INR",
            IsActive = true
        };

        var response = await SendAsync(
            HttpMethod.Put,
            $"{BaseUrl}/{secondRule.Id}",
            token,
            request);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task DeleteRule_WithExistingRule_ReturnsNoContent()
    {
        var policy = await CreatePolicyRecordAsync();

        var rule = await CreateRuleRecordAsync(policy.Id);

        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        var response = await SendAsync(
            HttpMethod.Delete,
            $"{BaseUrl}/{rule.Id}",
            token);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        using var scope = _fixture.Factory.Services.CreateScope();

        var db = scope.ServiceProvider.GetRequiredService<MTMSDbContext>();

        var deletedRule = await db.FareRules
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == rule.Id);

        Assert.Null(deletedRule);
    }

    [Fact]
    public async Task DeleteRule_WithUnknownId_ReturnsNotFound()
    {
        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        var response = await SendAsync(
            HttpMethod.Delete,
            $"{BaseUrl}/2147483647",
            token);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetRules_WithoutToken_ReturnsUnauthorized()
    {
        var response = await SendAsync(
            HttpMethod.Get,
            $"{BaseUrl}/policy/1");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task Operator_CanReadRules()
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
    public async Task Operator_CannotCreateRule()
    {
        var policy = await CreatePolicyRecordAsync();

        var token = await CreateUserAndGetAccessTokenAsync("Operator");

        var request = new
        {
            FarePolicyId = policy.Id,
            RuleCode = "OPERATOR_CREATE",
            RuleName = "Operator Create Test",
            Description = "Authorization test",
            RuleValue = 50m,
            RuleUnit = "INR",
            IsActive = true
        };

        var response = await SendAsync(
            HttpMethod.Post,
            BaseUrl,
            token,
            request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Operator_CannotUpdateRule()
    {
        var policy = await CreatePolicyRecordAsync();

        var rule = await CreateRuleRecordAsync(policy.Id);

        var token = await CreateUserAndGetAccessTokenAsync("Operator");

        var request = new
        {
            RuleCode = "OPERATOR_UPDATE",
            RuleName = "Operator Update Test",
            Description = "Authorization test",
            RuleValue = 75m,
            RuleUnit = "INR",
            IsActive = true
        };

        var response = await SendAsync(
            HttpMethod.Put,
            $"{BaseUrl}/{rule.Id}",
            token,
            request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Operator_CannotDeleteRule()
    {
        var policy = await CreatePolicyRecordAsync();

        var rule = await CreateRuleRecordAsync(policy.Id);

        var token = await CreateUserAndGetAccessTokenAsync("Operator");

        var response = await SendAsync(
            HttpMethod.Delete,
            $"{BaseUrl}/{rule.Id}",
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

    private async Task<FareRule> CreateRuleRecordAsync(
        int farePolicyId,
        string? ruleCode = null)
    {
        using var scope = _fixture.Factory.Services.CreateScope();

        var db = scope.ServiceProvider.GetRequiredService<MTMSDbContext>();

        var rule = new FareRule
        {
            FarePolicyId = farePolicyId,
            RuleCode = ruleCode ?? $"RULE_{Guid.NewGuid():N}"[..15],
            RuleName = $"Integration Rule {Guid.NewGuid():N}",
            Description = "Fare rule integration test",
            RuleValue = 50m,
            RuleUnit = "INR",
            IsActive = true
        };

        db.FareRules.Add(rule);

        await db.SaveChangesAsync();

        return rule;
    }

    private async Task<string> CreateUserAndGetAccessTokenAsync(
        string role)
    {
        var email = $"farerule-{Guid.NewGuid():N}@example.com";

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
                FullName = "Fare Rule Integration Test",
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
