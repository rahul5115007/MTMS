
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MTMS.Infrastructure.Data;
using MTMS.Infrastructure.Identity;
using MTMS.IntegrationTests.Fixtures;

namespace MTMS.IntegrationTests.Auth;

public class AuthApiIntegrationTests
    : IClassFixture<MTMSApiTestFixture>
{
    private readonly MTMSApiTestFixture _fixture;

    private const string TestPassword = "Api@Test123!";

    public AuthApiIntegrationTests(MTMSApiTestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Login_WithValidCredentials_ReturnsAccessAndRefreshTokens()
    {
        var user = await CreateTestUserAsync();

        var response = await _fixture.Client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new { email = user.Email, password = TestPassword });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        var root = document.RootElement;

        var accessToken = root.GetProperty("accessToken").GetString();
        var refreshToken = root.GetProperty("refreshToken").GetString();

        Assert.False(string.IsNullOrWhiteSpace(accessToken));
        Assert.False(string.IsNullOrWhiteSpace(refreshToken));
        Assert.Equal(3, accessToken!.Split('.').Length);
        Assert.NotEqual(accessToken, refreshToken);
    }

    [Fact]
    public async Task Login_WithIncorrectPassword_ReturnsUnauthorized()
    {
        var user = await CreateTestUserAsync();

        var response = await _fixture.Client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new
            {
                email = user.Email,
                password = "WrongPassword123!"
            });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_WithUnknownEmail_ReturnsUnauthorized()
    {
        var response = await _fixture.Client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new
            {
                email = $"unknown-{Guid.NewGuid():N}@mtms.test",
                password = TestPassword
            });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_WithMissingPassword_ReturnsBadRequest()
    {
        var response = await _fixture.Client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new
            {
                email = $"missing-{Guid.NewGuid():N}@mtms.test"
            });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Refresh_WithValidToken_RotatesTokenSuccessfully()
    {
        var user = await CreateTestUserAsync();
        var oldRefreshToken = await LoginAndGetRefreshTokenAsync(user.Email!);

        var response = await _fixture.Client.PostAsJsonAsync(
            "/api/v1/auth/refresh",
            new { refreshToken = oldRefreshToken });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        var root = document.RootElement;

        var newAccessToken =
            root.GetProperty("accessToken").GetString();

        var newRefreshToken =
            root.GetProperty("refreshToken").GetString();

        Assert.False(string.IsNullOrWhiteSpace(newAccessToken));
        Assert.False(string.IsNullOrWhiteSpace(newRefreshToken));
        Assert.NotEqual(oldRefreshToken, newRefreshToken);

        using var scope = _fixture.Factory.Services.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<MTMSDbContext>();

        var oldHash = HashToken(oldRefreshToken);
        var newHash = HashToken(newRefreshToken!);

        var oldRecord = await dbContext.RefreshTokens
            .SingleAsync(token => token.TokenHash == oldHash);

        var newRecord = await dbContext.RefreshTokens
            .SingleAsync(token => token.TokenHash == newHash);

        Assert.NotNull(oldRecord.RevokedAtUtc);
        Assert.Equal(newHash, oldRecord.ReplacedByTokenHash);
        Assert.Null(newRecord.RevokedAtUtc);
        Assert.Equal(oldRecord.FamilyId, newRecord.FamilyId);

        // Reuse the old token.
        var oldTokenResponse = await _fixture.Client.PostAsJsonAsync(
            "/api/v1/auth/refresh",
            new { refreshToken = oldRefreshToken });

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            oldTokenResponse.StatusCode);

        // Reuse detection must revoke the newly issued token too.
        await dbContext.Entry(newRecord).ReloadAsync();

        Assert.NotNull(newRecord.RevokedAtUtc);
    }

    [Fact]
    public async Task Refresh_WhenOldTokenIsReused_RevokesEntireFamily()
    {
        var user = await CreateTestUserAsync();
        var originalToken = await LoginAndGetRefreshTokenAsync(user.Email!);

        var rotationResponse = await _fixture.Client.PostAsJsonAsync(
            "/api/v1/auth/refresh",
            new { refreshToken = originalToken });

        Assert.Equal(HttpStatusCode.OK, rotationResponse.StatusCode);

        using var document = JsonDocument.Parse(
            await rotationResponse.Content.ReadAsStringAsync());

        var currentRefreshToken = document.RootElement
            .GetProperty("refreshToken").GetString()!;

        var reuseResponse = await _fixture.Client.PostAsJsonAsync(
            "/api/v1/auth/refresh",
            new { refreshToken = originalToken });

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            reuseResponse.StatusCode);

        var currentTokenResponse = await _fixture.Client.PostAsJsonAsync(
            "/api/v1/auth/refresh",
            new { refreshToken = currentRefreshToken });

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            currentTokenResponse.StatusCode);

        using var scope = _fixture.Factory.Services.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<MTMSDbContext>();

        var originalHash = HashToken(originalToken);

        var originalRecord = await dbContext.RefreshTokens
            .SingleAsync(token => token.TokenHash == originalHash);

        var familyTokens = await dbContext.RefreshTokens
            .Where(token => token.FamilyId == originalRecord.FamilyId)
            .ToListAsync();

        Assert.NotEmpty(familyTokens);

        Assert.All(
            familyTokens,
            token => Assert.NotNull(token.RevokedAtUtc));
    }

    [Fact]
    public async Task Logout_WithValidRefreshToken_RevokesTokenFamily()
    {
        var user = await CreateTestUserAsync();
        var refreshToken = await LoginAndGetRefreshTokenAsync(user.Email!);

        var logoutResponse = await _fixture.Client.PostAsJsonAsync(
            "/api/v1/auth/logout",
            new { refreshToken });

        Assert.Equal(HttpStatusCode.NoContent, logoutResponse.StatusCode);

        var refreshResponse = await _fixture.Client.PostAsJsonAsync(
            "/api/v1/auth/refresh",
            new { refreshToken });

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            refreshResponse.StatusCode);

        using var scope = _fixture.Factory.Services.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<MTMSDbContext>();

        var tokenHash = HashToken(refreshToken);

        var record = await dbContext.RefreshTokens
            .SingleAsync(token => token.TokenHash == tokenHash);

        Assert.NotNull(record.RevokedAtUtc);
    }

    [Fact]
    public async Task Login_WithInactiveUser_ReturnsUnauthorized()
    {
        var user = await CreateTestUserAsync();

        using (var scope = _fixture.Factory.Services.CreateScope())
        {
            var userManager = scope.ServiceProvider
                .GetRequiredService<UserManager<ApplicationUser>>();

            var existingUser = await userManager.FindByIdAsync(user.Id);

            Assert.NotNull(existingUser);

            existingUser.IsActive = false;

            var result = await userManager.UpdateAsync(existingUser);

            Assert.True(
                result.Succeeded,
                string.Join("; ", result.Errors.Select(
                    error => error.Description)));
        }

        var response = await _fixture.Client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new
            {
                email = user.Email,
                password = TestPassword
            });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Refresh_WithInactiveUser_ReturnsUnauthorized()
    {
        var user = await CreateTestUserAsync();

        var refreshToken =
            await LoginAndGetRefreshTokenAsync(user.Email!);

        using (var scope = _fixture.Factory.Services.CreateScope())
        {
            var userManager = scope.ServiceProvider
                .GetRequiredService<UserManager<ApplicationUser>>();

            var existingUser = await userManager.FindByIdAsync(user.Id);

            Assert.NotNull(existingUser);

            existingUser.IsActive = false;

            var result = await userManager.UpdateAsync(existingUser);

            Assert.True(
                result.Succeeded,
                string.Join("; ", result.Errors.Select(
                    error => error.Description)));
        }

        var response = await _fixture.Client.PostAsJsonAsync(
            "/api/v1/auth/refresh",
            new { refreshToken });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Refresh_WithExpiredToken_ReturnsUnauthorized()
    {
        var user = await CreateTestUserAsync();

        var refreshToken =
            await LoginAndGetRefreshTokenAsync(user.Email!);

        var tokenHash = HashToken(refreshToken);

        using (var scope = _fixture.Factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider
                .GetRequiredService<MTMSDbContext>();

            var token = await dbContext.RefreshTokens
                .SingleAsync(item => item.TokenHash == tokenHash);

            token.ExpiresAtUtc = DateTime.UtcNow.AddMinutes(-10);

            await dbContext.SaveChangesAsync();
        }

        var response = await _fixture.Client.PostAsJsonAsync(
            "/api/v1/auth/refresh",
            new { refreshToken });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_AfterFiveFailedAttempts_ReturnsUnauthorized()
    {
        var user = await CreateTestUserAsync();

        for (var attempt = 1; attempt <= 5; attempt++)
        {
            var response = await _fixture.Client.PostAsJsonAsync(
                "/api/v1/auth/login",
                new
                {
                    email = user.Email,
                    password = "WrongPassword123!"
                });

            Assert.Equal(
                HttpStatusCode.Unauthorized,
                response.StatusCode);
        }

        var lockedResponse = await _fixture.Client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new
            {
                email = user.Email,
                password = TestPassword
            });

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            lockedResponse.StatusCode);
    }

    private async Task<ApplicationUser> CreateTestUserAsync()
    {
        using var scope = _fixture.Factory.Services.CreateScope();

        var userManager = scope.ServiceProvider
            .GetRequiredService<UserManager<ApplicationUser>>();

        var uniqueEmail = $"api-{Guid.NewGuid():N}@mtms.test";

        var user = new ApplicationUser
        {
            UserName = uniqueEmail,
            Email = uniqueEmail,
            EmailConfirmed = true,
            FullName = "API Integration Test User",
            IsActive = true
        };

        var result = await userManager.CreateAsync(user, TestPassword);

        Assert.True(
            result.Succeeded,
            string.Join("; ", result.Errors.Select(
                error => error.Description)));

        return user;
    }

    private async Task<string> LoginAndGetRefreshTokenAsync(string email)
    {
        var response = await _fixture.Client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new { email, password = TestPassword });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        return document.RootElement
            .GetProperty("refreshToken")
            .GetString()!;
    }

    private static string HashToken(string token)
    {
        var bytes = Encoding.UTF8.GetBytes(token);
        var hash = SHA256.HashData(bytes);

        return Convert.ToHexString(hash);
    }
}
