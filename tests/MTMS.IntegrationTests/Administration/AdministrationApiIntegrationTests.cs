
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

using MTMS.Infrastructure.Identity;
using MTMS.IntegrationTests.Fixtures;

using Xunit;

namespace MTMS.IntegrationTests.Administration;

public class AdministrationApiIntegrationTests
    : IClassFixture<MTMSApiTestFixture>
{
    private readonly MTMSApiTestFixture _fixture;

    private const string TestPassword = "Api@Test123!";

    private const string BaseUrl =
        "/api/v1/administration";

    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);

    public AdministrationApiIntegrationTests(
        MTMSApiTestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task GetUsers_WithoutToken_ReturnsUnauthorized()
    {
        var response = await _fixture.Client.GetAsync(
            $"{BaseUrl}/users");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task GetUsers_WithOperatorRole_ReturnsForbidden()
    {
        using var client =
            await CreateAuthenticatedClientAsync("Operator");

        var response = await client.GetAsync(
            $"{BaseUrl}/users");

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    [Fact]
    public async Task GetUsers_WithAdminRole_ReturnsOk()
    {
        using var client = await CreateAuthenticatedClientAsync("Admin");

        var response = await client.GetAsync($"{BaseUrl}/users");

        var responseBody = await response.Content.ReadAsStringAsync();

        Assert.True(
            response.StatusCode == HttpStatusCode.OK,
            $"Expected OK but received {(int)response.StatusCode} " +
            $"{response.StatusCode}. Response: {responseBody}");

        var users = JsonSerializer.Deserialize<JsonElement>(responseBody);

        Assert.Equal(JsonValueKind.Array, users.ValueKind);
    }
    [Fact]
    public async Task GetUserById_WithExistingUser_ReturnsOk()
    {
        var testUser = await CreateTestUserAsync("Operator");

        using var client =
            await CreateAuthenticatedClientAsync("Admin");

        var response = await client.GetAsync(
            $"{BaseUrl}/users/{testUser.Id}");

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var user = await response.Content
            .ReadFromJsonAsync<JsonElement>();

        Assert.Equal(
            testUser.Email,
            user.GetProperty("email").GetString());
    }

    [Fact]
    public async Task GetUserById_WithInvalidId_ReturnsNotFound()
    {
        using var client =
            await CreateAuthenticatedClientAsync("Admin");

        var response = await client.GetAsync(
            $"{BaseUrl}/users/invalid-user-id");

        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    [Fact]
    public async Task CreateUser_WithValidRequest_ReturnsCreated()
    {
        using var client =
            await CreateAuthenticatedClientAsync("Admin");

        var email = NewEmail();

        var request = new
        {
            FullName = "Administration Test User",
            Email = email,
            Password = TestPassword,
            Role = "Operator"
        };

        var response = await client.PostAsJsonAsync(
            $"{BaseUrl}/users",
            request);

        Assert.Equal(
            HttpStatusCode.Created,
            response.StatusCode);

        var createdUser = await response.Content
            .ReadFromJsonAsync<JsonElement>();

        Assert.Equal(
            email,
            createdUser.GetProperty("email").GetString());

        Assert.Equal(
            "Operator",
            createdUser.GetProperty("role").GetString());

        Assert.True(
            createdUser.GetProperty("isActive").GetBoolean());
    }

    [Fact]
    public async Task CreateUser_WithDuplicateEmail_ReturnsConflict()
    {
        var existingUser = await CreateTestUserAsync("Operator");

        using var client =
            await CreateAuthenticatedClientAsync("Admin");

        var request = new
        {
            FullName = "Duplicate Test User",
            Email = existingUser.Email,
            Password = TestPassword,
            Role = "Operator"
        };

        var response = await client.PostAsJsonAsync(
            $"{BaseUrl}/users",
            request);

        Assert.Equal(
            HttpStatusCode.Conflict,
            response.StatusCode);
    }

    [Fact]
    public async Task CreateUser_WithInvalidRole_ReturnsBadRequest()
    {
        using var client =
            await CreateAuthenticatedClientAsync("Admin");

        var request = new
        {
            FullName = "Invalid Role User",
            Email = NewEmail(),
            Password = TestPassword,
            Role = "InvalidRole"
        };

        var response = await client.PostAsJsonAsync(
            $"{BaseUrl}/users",
            request);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task DeactivateAndActivateUser_WithAdmin_ReturnsOk()
    {
        var targetUser = await CreateTestUserAsync("Operator");

        using var client =
            await CreateAuthenticatedClientAsync("Admin");

        var deactivateResponse = await client.PutAsync(
            $"{BaseUrl}/users/{targetUser.Id}/deactivate",
            null);

        Assert.Equal(
            HttpStatusCode.OK,
            deactivateResponse.StatusCode);

        var deactivatedUser = await deactivateResponse.Content
            .ReadFromJsonAsync<JsonElement>();

        Assert.False(
            deactivatedUser.GetProperty("isActive").GetBoolean());

        var activateResponse = await client.PutAsync(
            $"{BaseUrl}/users/{targetUser.Id}/activate",
            null);

        Assert.Equal(
            HttpStatusCode.OK,
            activateResponse.StatusCode);

        var activatedUser = await activateResponse.Content
            .ReadFromJsonAsync<JsonElement>();

        Assert.True(
            activatedUser.GetProperty("isActive").GetBoolean());
    }

    [Fact]
    public async Task DeactivateUser_WithOperatorRole_ReturnsForbidden()
    {
        var targetUser = await CreateTestUserAsync("Operator");

        using var client =
            await CreateAuthenticatedClientAsync("Operator");

        var response = await client.PutAsync(
            $"{BaseUrl}/users/{targetUser.Id}/deactivate",
            null);

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    [Fact]
    public async Task DeactivateUser_WhenAlreadyInactive_ReturnsConflict()
    {
        var targetUser = await CreateTestUserAsync("Operator");

        using var client =
            await CreateAuthenticatedClientAsync("Admin");

        var firstResponse = await client.PutAsync(
            $"{BaseUrl}/users/{targetUser.Id}/deactivate",
            null);

        Assert.Equal(
            HttpStatusCode.OK,
            firstResponse.StatusCode);

        var secondResponse = await client.PutAsync(
            $"{BaseUrl}/users/{targetUser.Id}/deactivate",
            null);

        Assert.Equal(
            HttpStatusCode.Conflict,
            secondResponse.StatusCode);
    }

    [Fact]
    public async Task DeactivateUser_WhenTargetDoesNotExist_ReturnsNotFound()
    {
        using var client =
            await CreateAuthenticatedClientAsync("Admin");

        var response = await client.PutAsync(
            $"{BaseUrl}/users/non-existing-user/deactivate",
            null);

        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    [Fact]
    public async Task DeactivateUser_WhenAdminDeactivatesSelf_ReturnsConflict()
    {
        var admin = await CreateTestUserAsync("Admin");

        using var client =
            await CreateAuthenticatedClientAsync(
                "Admin",
                admin.Email);

        var response = await client.PutAsync(
            $"{BaseUrl}/users/{admin.Id}/deactivate",
            null);

        Assert.Equal(
            HttpStatusCode.Conflict,
            response.StatusCode);
    }

    [Fact]
    public async Task GetAuditLogs_WithAdmin_ReturnsOk()
    {
        using var client =
            await CreateAuthenticatedClientAsync("Admin");

        var response = await client.GetAsync(
            $"{BaseUrl}/audit-logs");

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<JsonElement>();

        Assert.True(
            result.TryGetProperty("items", out _));

        Assert.True(
            result.TryGetProperty("currentPage", out _));

        Assert.True(
            result.TryGetProperty("totalRecords", out _));
    }

    [Fact]
    public async Task GetAuditLogs_WithOperator_ReturnsForbidden()
    {
        using var client =
            await CreateAuthenticatedClientAsync("Operator");

        var response = await client.GetAsync(
            $"{BaseUrl}/audit-logs");

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    [Fact]
    public async Task GetAuditLogs_WithInvalidDateRange_ReturnsBadRequest()
    {
        using var client =
            await CreateAuthenticatedClientAsync("Admin");

        var response = await client.GetAsync(
            $"{BaseUrl}/audit-logs?fromDate=2026-12-20&toDate=2026-12-10");

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task GetAuditLogs_WithInvalidPageSize_ReturnsBadRequest()
    {
        using var client =
            await CreateAuthenticatedClientAsync("Admin");

        var response = await client.GetAsync(
            $"{BaseUrl}/audit-logs?page=1&pageSize=101");

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    private async Task<HttpClient> CreateAuthenticatedClientAsync(
        string role,
        string? existingEmail = null)
    {
        var email = existingEmail ?? NewEmail();

        string userId;

        using (var scope = _fixture.Factory.Services.CreateScope())
        {
            var services = scope.ServiceProvider;

            var userManager = services
                .GetRequiredService<UserManager<ApplicationUser>>();

            var roleManager = services
                .GetRequiredService<RoleManager<IdentityRole>>();

            var user = await userManager.FindByEmailAsync(email);

            if (user == null)
            {
                user = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    EmailConfirmed = true,
                    FullName = $"Test {role}",
                    IsActive = true
                };

                var createResult = await userManager.CreateAsync(
                    user,
                    TestPassword);

                Assert.True(
                    createResult.Succeeded,
                    string.Join(
                        "; ",
                        createResult.Errors.Select(
                            error => error.Description)));
            }

            if (!await roleManager.RoleExistsAsync(role))
            {
                var roleResult = await roleManager.CreateAsync(
                    new IdentityRole(role));

                Assert.True(
                    roleResult.Succeeded,
                    string.Join(
                        "; ",
                        roleResult.Errors.Select(
                            error => error.Description)));
            }

            if (!await userManager.IsInRoleAsync(user, role))
            {
                var addRoleResult = await userManager.AddToRoleAsync(
                    user,
                    role);

                Assert.True(
                    addRoleResult.Succeeded,
                    string.Join(
                        "; ",
                        addRoleResult.Errors.Select(
                            error => error.Description)));
            }

            user.IsActive = true;

            var updateResult = await userManager.UpdateAsync(user);

            Assert.True(
                updateResult.Succeeded,
                string.Join(
                    "; ",
                    updateResult.Errors.Select(
                        error => error.Description)));

            userId = user.Id;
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

        var loginResult = await loginResponse.Content
            .ReadFromJsonAsync<JsonElement>();

        var accessToken = loginResult
            .GetProperty("accessToken")
            .GetString();

        Assert.False(
            string.IsNullOrWhiteSpace(accessToken));

        var client = _fixture.Factory.CreateClient();

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue(
                "Bearer",
                accessToken);

        return client;
    }

    private async Task<(string Id, string Email)> CreateTestUserAsync(
        string role)
    {
        var email = NewEmail();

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
                string.Join(
                    "; ",
                    roleResult.Errors.Select(
                        error => error.Description)));
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FullName = $"Test {role}",
            IsActive = true
        };

        var createResult = await userManager.CreateAsync(
            user,
            TestPassword);

        Assert.True(
            createResult.Succeeded,
            string.Join(
                "; ",
                createResult.Errors.Select(
                    error => error.Description)));

        var addRoleResult = await userManager.AddToRoleAsync(
            user,
            role);

        Assert.True(
            addRoleResult.Succeeded,
            string.Join(
                "; ",
                addRoleResult.Errors.Select(
                    error => error.Description)));

        return (user.Id, email);
    }

    private static string NewEmail()
    {
        return $"admin-api-{Guid.NewGuid():N}@mtms.test";
    }
}
