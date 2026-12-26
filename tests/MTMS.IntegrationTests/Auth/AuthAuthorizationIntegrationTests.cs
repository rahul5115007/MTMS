
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using MTMS.Infrastructure.Identity;
using MTMS.IntegrationTests.Fixtures;

namespace MTMS.IntegrationTests.Auth;

public class AuthAuthorizationIntegrationTests
    : IClassFixture<MTMSApiTestFixture>
{
    private readonly MTMSApiTestFixture _fixture;

    private const string TestPassword = "Api@Test123!";

    public AuthAuthorizationIntegrationTests(
        MTMSApiTestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task ProtectedEndpoint_WithoutToken_ReturnsUnauthorized()
    {
        var response = await _fixture.Client.GetAsync(
            "/api/v1/AuthTest");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task ProtectedEndpoint_WithInvalidToken_ReturnsUnauthorized()
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            "/api/v1/AuthTest");

        request.Headers.Authorization =
            new AuthenticationHeaderValue(
                "Bearer",
                "invalid.jwt.token");

        var response = await _fixture.Client.SendAsync(request);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    
    [Fact]
    
    public async Task AdminEndpoint_WithAdminRole_ReturnsOk()
    {
        var client = await CreateAuthenticatedClientAsync("Admin");

        var response = await client.GetAsync(
            "/api/v1/AuthTest/admin");

        var authenticationHeader =
            response.Headers.WwwAuthenticate.FirstOrDefault()?.ToString()
            ?? "No authentication header";

        var body = await response.Content.ReadAsStringAsync();

        Assert.True(
            response.StatusCode == HttpStatusCode.OK,
            $"Expected 200, received {(int)response.StatusCode}. " +
            $"WWW-Authenticate: {authenticationHeader}. " +
            $"Response: {body}");

        Assert.Contains("Admin access successful", body);

        client.Dispose();
    }
    [Fact]
    public async Task AdminEndpoint_WithOperatorRole_ReturnsForbidden()
    {
        var client = await CreateAuthenticatedClientAsync("Operator");

        var response = await client.GetAsync(
            "/api/v1/AuthTest/admin");

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);

        client.Dispose();
    }

    [Fact]
    public async Task OperatorEndpoint_WithOperatorRole_ReturnsOk()
    {
        var client = await CreateAuthenticatedClientAsync("Operator");

        var response = await client.GetAsync(
            "/api/v1/AuthTest/operator");

        Assert.True(
    response.StatusCode == HttpStatusCode.OK,
    $"Status: {(int)response.StatusCode}; " +
    $"WWW-Authenticate: " +
    $"{response.Headers.WwwAuthenticate.FirstOrDefault()}");

        client.Dispose();
    }

    [Fact]
    public async Task OperatorEndpoint_WithAdminRole_ReturnsForbidden()
    {
        var client = await CreateAuthenticatedClientAsync("Admin");

        var response = await client.GetAsync(
            "/api/v1/AuthTest/operator");

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);

        client.Dispose();
    }

    private async Task<HttpClient> CreateAuthenticatedClientAsync(
        string role)
    {
        var email =
            $"auth-{role.ToLowerInvariant()}-{Guid.NewGuid():N}@mtms.test";

        string userId;

        using (var scope = _fixture.Factory.Services.CreateScope())
        {
            var userManager = scope.ServiceProvider
                .GetRequiredService<UserManager<ApplicationUser>>();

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
                string.Join("; ", createResult.Errors.Select(
                    error => error.Description)));

            var roleManager = scope.ServiceProvider
     .GetRequiredService<RoleManager<IdentityRole>>();

            var roleExists = await roleManager.RoleExistsAsync(role);

            if (!roleExists)
            {
                var roleResult = await roleManager.CreateAsync(
                    new IdentityRole(role));

                Assert.True(
                    roleResult.Succeeded,
                    string.Join("; ", roleResult.Errors.Select(
                        error => error.Description)));
            }
            var addRoleResult = await userManager.AddToRoleAsync(
                user,
                role);

            Assert.True(
                addRoleResult.Succeeded,
                string.Join("; ", addRoleResult.Errors.Select(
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

        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

        var json = await loginResponse.Content.ReadAsStringAsync();

        using var document = JsonDocument.Parse(json);

        var accessToken = document.RootElement
            .GetProperty("accessToken")
            .GetString();

        Assert.False(string.IsNullOrWhiteSpace(accessToken));

        var client = _fixture.Factory.CreateClient();

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue(
                "Bearer",
                accessToken);

        return client;
    }
}
