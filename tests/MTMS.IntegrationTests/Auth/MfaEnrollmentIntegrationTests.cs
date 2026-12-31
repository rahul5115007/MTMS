
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

using MTMS.API.DTOs;
using MTMS.Infrastructure.Identity;
using MTMS.IntegrationTests.Fixtures;

using Xunit;

namespace MTMS.IntegrationTests.Auth;

public class MfaEnrollmentIntegrationTests
    : IClassFixture<MTMSApiTestFixture>
{
    private const string Password = "MfaEnrollment@12345";

    private readonly MTMSApiTestFixture _fixture;

    public MfaEnrollmentIntegrationTests(MTMSApiTestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task ConfirmEnrollment_WithValidTotp_ShouldEnableMfaAndReturnTenRecoveryCodes()
    {
        var (user, accessToken) = await CreateAndLoginUserAsync();

        using var client = CreateAuthenticatedClient(accessToken);

        var enrollmentResponse = await client.PostAsync(
            "/api/v1/mfa/enrollment",
            null);

        Assert.Equal(HttpStatusCode.OK, enrollmentResponse.StatusCode);

        var enrollment = await enrollmentResponse.Content
            .ReadFromJsonAsync<MfaEnrollmentResponse>();

        Assert.NotNull(enrollment);
        Assert.False(string.IsNullOrWhiteSpace(enrollment.SetupUri));

        var secret = ExtractSecret(enrollment.SetupUri);
        var code = GenerateTotp(secret);

        var confirmationResponse = await client.PostAsJsonAsync(
            "/api/v1/mfa/enrollment/confirm",
            new ConfirmMfaEnrollmentRequest
            {
                Code = code
            });

        Assert.Equal(HttpStatusCode.OK, confirmationResponse.StatusCode);

        var confirmation = await confirmationResponse.Content
            .ReadFromJsonAsync<ConfirmMfaEnrollmentResponse>();

        Assert.NotNull(confirmation);
        Assert.True(confirmation.Enabled);
        Assert.NotNull(confirmation.RecoveryCodes);
        Assert.Equal(10, confirmation.RecoveryCodes.Count);

        Assert.Equal(
            "no-store",
            confirmationResponse.Headers.CacheControl?.ToString());

        var statusResponse = await client.GetAsync(
            "/api/v1/mfa/status");

        Assert.Equal(HttpStatusCode.OK, statusResponse.StatusCode);

        using var statusJson = JsonDocument.Parse(
            await statusResponse.Content.ReadAsStringAsync());

        Assert.True(
            statusJson.RootElement.GetProperty("enabled").GetBoolean());

        Assert.Equal(
            10,
            statusJson.RootElement
                .GetProperty("remainingRecoveryCodes")
                .GetInt32());
    }

    [Fact]
    public async Task ConfirmEnrollment_WithInvalidTotp_ShouldNotEnableMfa()
    {
        var (_, accessToken) = await CreateAndLoginUserAsync();

        using var client = CreateAuthenticatedClient(accessToken);

        var enrollmentResponse = await client.PostAsync(
            "/api/v1/mfa/enrollment",
            null);

        Assert.Equal(HttpStatusCode.OK, enrollmentResponse.StatusCode);

        var confirmationResponse = await client.PostAsJsonAsync(
            "/api/v1/mfa/enrollment/confirm",
            new ConfirmMfaEnrollmentRequest
            {
                Code = "000000"
            });

        Assert.Equal(
            HttpStatusCode.BadRequest,
            confirmationResponse.StatusCode);

        var statusResponse = await client.GetAsync(
            "/api/v1/mfa/status");

        Assert.Equal(HttpStatusCode.OK, statusResponse.StatusCode);

        using var statusJson = JsonDocument.Parse(
            await statusResponse.Content.ReadAsStringAsync());

        Assert.False(
            statusJson.RootElement.GetProperty("enabled").GetBoolean());
    }

    [Fact]
    public async Task ConfirmEnrollment_WithReusedTotp_ShouldRejectSecondConfirmation()
    {
        var (_, accessToken) = await CreateAndLoginUserAsync();

        using var client = CreateAuthenticatedClient(accessToken);

        var enrollmentResponse = await client.PostAsync(
            "/api/v1/mfa/enrollment",
            null);

        Assert.Equal(HttpStatusCode.OK, enrollmentResponse.StatusCode);

        var enrollment = await enrollmentResponse.Content
            .ReadFromJsonAsync<MfaEnrollmentResponse>();

        Assert.NotNull(enrollment);

        var secret = ExtractSecret(enrollment.SetupUri);
        var code = GenerateTotp(secret);

        var firstResponse = await client.PostAsJsonAsync(
            "/api/v1/mfa/enrollment/confirm",
            new ConfirmMfaEnrollmentRequest
            {
                Code = code
            });

        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);

        var secondResponse = await client.PostAsJsonAsync(
            "/api/v1/mfa/enrollment/confirm",
            new ConfirmMfaEnrollmentRequest
            {
                Code = code
            });

        Assert.Equal(
            HttpStatusCode.BadRequest,
            secondResponse.StatusCode);
    }

    [Fact]
    public async Task BeginEnrollment_WhenMfaAlreadyEnabled_ShouldReturnConflict()
    {
        var (user, accessToken) = await CreateAndLoginUserAsync();

        using (var scope = _fixture.Factory.Services.CreateScope())
        {
            var userManager = scope.ServiceProvider
                .GetRequiredService<UserManager<ApplicationUser>>();

            var testUser = await userManager.FindByIdAsync(user.Id);

            Assert.NotNull(testUser);

            var result = await userManager.SetTwoFactorEnabledAsync(
                testUser,
                true);

            Assert.True(result.Succeeded);
        }

        using var client = CreateAuthenticatedClient(accessToken);

        var response = await client.PostAsync(
            "/api/v1/mfa/enrollment",
            null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    private async Task<(ApplicationUser User, string AccessToken)>
        CreateAndLoginUserAsync()
    {
        var email = $"mfa-enrollment-{Guid.NewGuid():N}@example.com";

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = "MFA Enrollment Test User",
            EmailConfirmed = true,
            IsActive = true
        };

        using (var scope = _fixture.Factory.Services.CreateScope())
        {
            var userManager = scope.ServiceProvider
                .GetRequiredService<UserManager<ApplicationUser>>();

            var result = await userManager.CreateAsync(user, Password);

            Assert.True(
                result.Succeeded,
                string.Join("; ", result.Errors.Select(e => e.Description)));
        }

        var loginResponse = await _fixture.Client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new
            {
                Email = email,
                Password
            });

        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

        var login = await loginResponse.Content
            .ReadFromJsonAsync<LoginResponse>();

        Assert.NotNull(login);
        Assert.False(string.IsNullOrWhiteSpace(login.AccessToken));

        return (user, login.AccessToken);
    }

    private HttpClient CreateAuthenticatedClient(string accessToken)
    {
        var client = _fixture.Factory.CreateClient();

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", accessToken);

        return client;
    }

    private static string ExtractSecret(string setupUri)
    {
        var uri = new Uri(setupUri);

        foreach (var parameter in uri.Query.TrimStart('?').Split('&'))
        {
            var parts = parameter.Split('=', 2);

            if (parts.Length == 2 &&
                parts[0] == "secret")
            {
                return Uri.UnescapeDataString(
                    parts[1].Replace("+", " "));
            }
        }

        throw new InvalidOperationException(
            "The authenticator setup URI did not contain a secret.");
    }

    private static string GenerateTotp(string secret)
    {
        var key = Base32Decode(secret);

        var timeStep =
            DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 30;

        var counter = BitConverter.GetBytes(timeStep);

        if (BitConverter.IsLittleEndian)
        {
            Array.Reverse(counter);
        }

        using var hmac = new HMACSHA1(key);

        var hash = hmac.ComputeHash(counter);

        var offset = hash[^1] & 0x0F;

        var binaryCode =
            ((hash[offset] & 0x7F) << 24) |
            ((hash[offset + 1] & 0xFF) << 16) |
            ((hash[offset + 2] & 0xFF) << 8) |
            (hash[offset + 3] & 0xFF);

        return (binaryCode % 1_000_000).ToString("D6");
    }

    private static byte[] Base32Decode(string input)
    {
        const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

        var result = new List<byte>();
        var buffer = 0;
        var bitsLeft = 0;

        foreach (var character in input.TrimEnd('=').ToUpperInvariant())
        {
            var value = alphabet.IndexOf(character);

            if (value < 0)
            {
                throw new FormatException("Invalid Base32 character.");
            }

            buffer = (buffer << 5) | value;
            bitsLeft += 5;

            if (bitsLeft >= 8)
            {
                result.Add((byte)(buffer >> (bitsLeft - 8)));
                bitsLeft -= 8;
            }
        }

        return result.ToArray();
    }
}
