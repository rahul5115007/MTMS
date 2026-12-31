
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MTMS.API.DTOs;
using MTMS.Application.Interfaces;
using MTMS.Infrastructure.Data;
using MTMS.Infrastructure.Identity;
using MTMS.IntegrationTests.Fixtures;
using Xunit;

namespace MTMS.IntegrationTests.Auth;

public class MfaLoginIntegrationTests
    : IClassFixture<MTMSApiTestFixture>
{
    private const string Password = "MfaTest@12345";

    private readonly MTMSApiTestFixture _fixture;

    public MfaLoginIntegrationTests(MTMSApiTestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Login_WithValidTotp_ShouldReturnAuthenticationTokens()
    {
        var (user, secret) = await CreateMfaUserAsync();

        var challenge = await LoginAndGetChallengeAsync(user.Email!);

        var code = GenerateTotp(secret);

        var response = await VerifyMfaAsync(
            challenge.ChallengeToken,
            code);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<LoginResponse>();

        Assert.NotNull(result);
        Assert.False(string.IsNullOrWhiteSpace(result.AccessToken));
        Assert.False(string.IsNullOrWhiteSpace(result.RefreshToken));
    }

    [Fact]
    public async Task Login_WithReusedTotpTimeStep_ShouldRejectReplay()
    {
        var (user, secret) = await CreateMfaUserAsync();

        var firstChallenge = await LoginAndGetChallengeAsync(user.Email!);

        var code = GenerateTotp(secret);

        var firstResponse = await VerifyMfaAsync(
            firstChallenge.ChallengeToken,
            code);

        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);

        // Obtain a fresh challenge but reuse the same TOTP code.
        var secondChallenge = await LoginAndGetChallengeAsync(user.Email!);

        var secondResponse = await VerifyMfaAsync(
            secondChallenge.ChallengeToken,
            code);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            secondResponse.StatusCode);
    }


    [Fact]
    public async Task Login_WithSameTotpFromConcurrentChallenges_ShouldAllowOnlyOne()
    {
        var (user, secret) = await CreateMfaUserAsync();

        // Create two independent MFA challenges for the same user.
        var firstChallenge = await LoginAndGetChallengeAsync(user.Email!);
        var secondChallenge = await LoginAndGetChallengeAsync(user.Email!);

        // Both requests attempt to use the same authenticator code.
        var code = GenerateTotp(secret);

        var firstTask = VerifyMfaAsync(
            firstChallenge.ChallengeToken,
            code);

        var secondTask = VerifyMfaAsync(
            secondChallenge.ChallengeToken,
            code);

        var responses = await Task.WhenAll(firstTask, secondTask);

        var successCount = responses.Count(
            response => response.StatusCode == HttpStatusCode.OK);

        var rejectedCount = responses.Count(
            response => response.StatusCode == HttpStatusCode.Unauthorized);

        Assert.Equal(1, successCount);
        Assert.Equal(1, rejectedCount);
    }


    [Fact]
    public async Task Login_WithValidRecoveryCode_ShouldReturnAuthenticationTokens()
    {
        var (user, _) = await CreateMfaUserAsync();

        var recoveryCodes = await GenerateRecoveryCodesAsync(user.Id);

        Assert.NotEmpty(recoveryCodes);

        var challenge = await LoginAndGetChallengeAsync(user.Email!);

        var response = await VerifyMfaAsync(
            challenge.ChallengeToken,
            recoveryCodes[0]);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<LoginResponse>();

        Assert.NotNull(result);
        Assert.False(string.IsNullOrWhiteSpace(result.AccessToken));
        Assert.False(string.IsNullOrWhiteSpace(result.RefreshToken));
    }

    [Fact]
    public async Task Login_WithReusedRecoveryCode_ShouldRejectSecondAttempt()
    {
        var (user, _) = await CreateMfaUserAsync();

        var recoveryCodes = await GenerateRecoveryCodesAsync(user.Id);

        var challenge = await LoginAndGetChallengeAsync(user.Email!);

        var firstResponse = await VerifyMfaAsync(
            challenge.ChallengeToken,
            recoveryCodes[0]);

        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);

        // A recovery code is single-use.
        var secondChallenge = await LoginAndGetChallengeAsync(user.Email!);

        var secondResponse = await VerifyMfaAsync(
            secondChallenge.ChallengeToken,
            recoveryCodes[0]);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            secondResponse.StatusCode);
    }


    [Fact]
    public async Task Login_WithConcurrentRecoveryCodeRedemption_ShouldAllowOnlyOne()
    {
        var (user, _) = await CreateMfaUserAsync();

        var recoveryCodes = await GenerateRecoveryCodesAsync(user.Id);

        Assert.NotEmpty(recoveryCodes);

        var challenge = await LoginAndGetChallengeAsync(user.Email!);

        var firstTask = VerifyMfaAsync(
            challenge.ChallengeToken,
            recoveryCodes[0]);

        var secondTask = VerifyMfaAsync(
            challenge.ChallengeToken,
            recoveryCodes[0]);

        var responses = await Task.WhenAll(firstTask, secondTask);

        var successCount = responses.Count(
            response => response.StatusCode == HttpStatusCode.OK);

        var rejectedCount = responses.Count(
            response => response.StatusCode == HttpStatusCode.Unauthorized);

        Assert.Equal(1, successCount);
        Assert.Equal(1, rejectedCount);
    }


    [Fact]
    public async Task Login_AfterFiveInvalidMfaAttempts_ShouldBlockChallenge()
    {
        var (user, _) = await CreateMfaUserAsync();

        var challenge = await LoginAndGetChallengeAsync(user.Email!);

        for (var attempt = 1; attempt <= 5; attempt++)
        {
            var response = await VerifyMfaAsync(
                challenge.ChallengeToken,
                "000000");

            Assert.Equal(
                HttpStatusCode.Unauthorized,
                response.StatusCode);
        }

        using var scope = _fixture.Factory.Services.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<MTMSDbContext>();

        var storedChallenge = await dbContext.MfaLoginChallenges
            .SingleAsync(c => c.UserId == user.Id);

        Assert.Equal(5, storedChallenge.FailedAttempts);

        var blockedResponse = await VerifyMfaAsync(
            challenge.ChallengeToken,
            "000000");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            blockedResponse.StatusCode);
    }

    [Fact]
    public async Task Login_WithExpiredMfaChallenge_ShouldRejectVerification()
    {
        var (user, _) = await CreateMfaUserAsync();

        var challenge = await LoginAndGetChallengeAsync(user.Email!);

        using (var scope = _fixture.Factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider
                .GetRequiredService<MTMSDbContext>();

            var storedChallenge = await dbContext.MfaLoginChallenges
                .SingleAsync(c => c.UserId == user.Id);

            storedChallenge.ExpiresAtUtc = DateTime.UtcNow.AddMinutes(-1);

            await dbContext.SaveChangesAsync();
        }

        var response = await VerifyMfaAsync(
            challenge.ChallengeToken,
            GenerateTotp("JBSWY3DPEHPK3PXP"));

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task Login_WithConsumedChallenge_ShouldRejectReuse()
    {
        var (user, secret) = await CreateMfaUserAsync();

        var recoveryCodes = await GenerateRecoveryCodesAsync(user.Id);

        var challenge = await LoginAndGetChallengeAsync(user.Email!);

        var firstResponse = await VerifyMfaAsync(
            challenge.ChallengeToken,
            GenerateTotp(secret));

        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);

        // Try to use a different verification method
        // against the already-consumed challenge.
        var secondResponse = await VerifyMfaAsync(
            challenge.ChallengeToken,
            recoveryCodes[0]);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            secondResponse.StatusCode);
    }

    private async Task<(ApplicationUser User, string Secret)> CreateMfaUserAsync()
    {
        var secretBytes = RandomNumberGenerator.GetBytes(20);
        var secret = Base32Encode(secretBytes);

        var email = $"mfa-{Guid.NewGuid():N}@example.com";

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = "MFA Integration Test User",
            EmailConfirmed = true,
            IsActive = true,
            TwoFactorEnabled = true
        };

        using var scope = _fixture.Factory.Services.CreateScope();

        var userManager = scope.ServiceProvider
            .GetRequiredService<UserManager<ApplicationUser>>();

        var secretStore = scope.ServiceProvider
            .GetRequiredService<IAuthenticatorSecretStore>();

        var createResult = await userManager.CreateAsync(user, Password);

        Assert.True(
            createResult.Succeeded,
            string.Join("; ", createResult.Errors.Select(e => e.Description)));

        await secretStore.StoreAsync(user.Id, secret);

        return (user, secret);
    }

    private async Task<IReadOnlyList<string>> GenerateRecoveryCodesAsync(
        string userId)
    {
        using var scope = _fixture.Factory.Services.CreateScope();

        var recoveryCodeService = scope.ServiceProvider
            .GetRequiredService<IMfaRecoveryCodeService>();

        return await recoveryCodeService.GenerateAsync(userId);
    }

    private async Task<MfaLoginChallengeResponse> LoginAndGetChallengeAsync(
        string email)
    {
        var response = await _fixture.Client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new
            {
                Email = email,
                Password
            });

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);

        var challenge = await response.Content
            .ReadFromJsonAsync<MfaLoginChallengeResponse>();

        Assert.NotNull(challenge);
        Assert.True(challenge.MfaRequired);
        Assert.False(string.IsNullOrWhiteSpace(challenge.ChallengeToken));

        return challenge;
    }

    private async Task<HttpResponseMessage> VerifyMfaAsync(
        string challengeToken,
        string code)
    {
        return await _fixture.Client.PostAsJsonAsync(
            "/api/v1/auth/verify-mfa",
            new VerifyMfaLoginRequest
            {
                ChallengeToken = challengeToken,
                Code = code
            });
    }

    private static string GenerateTotp(string secret)
    {
        var key = Base32Decode(secret);

        var timeStep = DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 30;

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

        var otp = binaryCode % 1_000_000;

        return otp.ToString("D6");
    }

    private static string Base32Encode(byte[] data)
    {
        const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

        var result = new StringBuilder();
        var buffer = 0;
        var bitsLeft = 0;

        foreach (var value in data)
        {
            buffer = (buffer << 8) | value;
            bitsLeft += 8;

            while (bitsLeft >= 5)
            {
                result.Append(alphabet[(buffer >> (bitsLeft - 5)) & 31]);
                bitsLeft -= 5;
            }
        }

        if (bitsLeft > 0)
        {
            result.Append(alphabet[(buffer << (5 - bitsLeft)) & 31]);
        }

        return result.ToString();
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
