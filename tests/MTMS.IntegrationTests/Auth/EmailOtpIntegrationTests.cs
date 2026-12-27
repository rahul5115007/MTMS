
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using MTMS.Application.Models.Email;
using MTMS.Infrastructure.Data;
using MTMS.Infrastructure.Identity;
using MTMS.IntegrationTests.Fixtures;

namespace MTMS.IntegrationTests.Auth;

public class EmailOtpIntegrationTests
    : IClassFixture<MTMSApiTestFixture>
{
    private readonly MTMSApiTestFixture _fixture;

    private const string TestPassword = "Api@Test123!";

    public EmailOtpIntegrationTests(
        MTMSApiTestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task RequestOtp_WithConfirmedAccount_SendsEmail()
    {
        var email = CreateTestEmail();

        await CreateConfirmedUserAsync(email);

        var response = await RequestOtpAsync(email);

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);

        var message = GetOtpMessage(email);

        Assert.Contains("verification code", message.Subject);
        Assert.Contains("expires in 5 minutes", message.HtmlBody);

        var otp = ExtractOtp(message);

        Assert.Matches(@"^\d{6}$", otp);
    }

    [Fact]
    public async Task RequestOtp_WithUnknownEmail_ReturnsGenericResponse()
    {
        var email = CreateTestEmail();

        var response = await RequestOtpAsync(email);

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();

        Assert.Contains("eligible account", content);

        Assert.Equal(0, CountOtpEmailsFor(email));
    }

    [Fact]
    public async Task RequestOtp_WithinCooldown_DoesNotSendAnotherEmail()
    {
        var email = CreateTestEmail();

        await CreateConfirmedUserAsync(email);

        var firstResponse = await RequestOtpAsync(email);

        Assert.Equal(HttpStatusCode.Accepted, firstResponse.StatusCode);
        Assert.Equal(1, CountOtpEmailsFor(email));

        var secondResponse = await RequestOtpAsync(email);

        Assert.Equal(HttpStatusCode.Accepted, secondResponse.StatusCode);
        Assert.Equal(1, CountOtpEmailsFor(email));
    }

    [Fact]
    public async Task VerifyOtp_WithIncorrectCode_ReturnsUnauthorized()
    {
        var email = CreateTestEmail();

        var user = await CreateConfirmedUserAsync(email);

        await RequestOtpAsync(email);

        var correctOtp = ExtractOtp(GetOtpMessage(email));

        var incorrectOtp =
            correctOtp == "999999" ? "999998" : "999999";

        var response = await VerifyOtpAsync(email, incorrectOtp);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

        using var scope = _fixture.Factory.Services.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<MTMSDbContext>();

        var otpRecord = await dbContext.EmailOtps
            .SingleAsync(x => x.UserId == user.Id);

        Assert.Equal(1, otpRecord.FailedAttempts);
    }

    [Fact]
    public async Task VerifyOtp_WithExpiredCode_ReturnsUnauthorized()
    {
        var email = CreateTestEmail();

        var user = await CreateConfirmedUserAsync(email);

        await RequestOtpAsync(email);

        var otp = ExtractOtp(GetOtpMessage(email));

        using (var scope = _fixture.Factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider
                .GetRequiredService<MTMSDbContext>();

            var otpRecord = await dbContext.EmailOtps
                .SingleAsync(x => x.UserId == user.Id);

            otpRecord.ExpiresAtUtc = DateTime.UtcNow.AddMinutes(-1);

            await dbContext.SaveChangesAsync();
        }

        var response = await VerifyOtpAsync(email, otp);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task VerifyOtp_AfterMaximumFailedAttempts_ReturnsUnauthorized()
    {
        var email = CreateTestEmail();

        await CreateConfirmedUserAsync(email);

        await RequestOtpAsync(email);

        var correctOtp = ExtractOtp(GetOtpMessage(email));

        var incorrectOtp =
            correctOtp == "999999" ? "999998" : "999999";

        for (var attempt = 1; attempt <= 5; attempt++)
        {
            var response = await VerifyOtpAsync(
                email,
                incorrectOtp);

            Assert.Equal(
                HttpStatusCode.Unauthorized,
                response.StatusCode);
        }

        // The correct OTP must also be rejected after five failures.
        var finalResponse = await VerifyOtpAsync(email, correctOtp);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            finalResponse.StatusCode);
    }

    [Fact]
    public async Task VerifyOtp_WhenAlreadyUsed_ReturnsUnauthorized()
    {
        var email = CreateTestEmail();

        await CreateConfirmedUserAsync(email);

        await RequestOtpAsync(email);

        var otp = ExtractOtp(GetOtpMessage(email));

        var firstResponse = await VerifyOtpAsync(email, otp);

        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);

        var secondResponse = await VerifyOtpAsync(email, otp);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            secondResponse.StatusCode);
    }

    [Fact]
    public async Task VerifyOtp_WithValidCode_ReturnsTokensAndUserDetails()
    {
        var email = CreateTestEmail();

        await CreateConfirmedUserAsync(email);

        await RequestOtpAsync(email);

        var otp = ExtractOtp(GetOtpMessage(email));

        var response = await VerifyOtpAsync(email, otp);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.True(json.TryGetProperty("accessToken", out var accessToken));
        Assert.False(string.IsNullOrWhiteSpace(accessToken.GetString()));

        Assert.True(json.TryGetProperty("refreshToken", out var refreshToken));
        Assert.False(string.IsNullOrWhiteSpace(refreshToken.GetString()));

        Assert.Equal(
            email,
            json.GetProperty("email").GetString());

        Assert.Equal(
            "MTMS Integration Test User",
            json.GetProperty("fullName").GetString());

        Assert.Contains(
            "Operator",
            json.GetProperty("roles")
                .EnumerateArray()
                .Select(role => role.GetString()));
    }

    private async Task<ApplicationUser> CreateConfirmedUserAsync(
        string email)
    {
        using var scope = _fixture.Factory.Services.CreateScope();

        var userManager = scope.ServiceProvider
            .GetRequiredService<UserManager<ApplicationUser>>();

        var roleManager = scope.ServiceProvider
            .GetRequiredService<RoleManager<IdentityRole>>();

        if (!await roleManager.RoleExistsAsync("Operator"))
        {
            var roleResult = await roleManager.CreateAsync(
                new IdentityRole("Operator"));

            Assert.True(
                roleResult.Succeeded,
                string.Join("; ", roleResult.Errors.Select(
                    error => error.Description)));
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = "MTMS Integration Test User",
            IsActive = true,
            EmailConfirmed = true
        };

        var createResult = await userManager.CreateAsync(
            user,
            TestPassword);

        Assert.True(
            createResult.Succeeded,
            string.Join("; ", createResult.Errors.Select(
                error => error.Description)));

        var roleAssignment = await userManager.AddToRoleAsync(
            user,
            "Operator");

        Assert.True(
            roleAssignment.Succeeded,
            string.Join("; ", roleAssignment.Errors.Select(
                error => error.Description)));

        return user;
    }

    private async Task<HttpResponseMessage> RequestOtpAsync(string email)
    {
        return await _fixture.Client.PostAsJsonAsync(
            "/api/v1/auth/request-otp",
            new { Email = email });
    }

    private async Task<HttpResponseMessage> VerifyOtpAsync(
        string email,
        string otp)
    {
        return await _fixture.Client.PostAsJsonAsync(
            "/api/v1/auth/verify-otp",
            new
            {
                Email = email,
                Otp = otp
            });
    }

    private EmailMessage GetOtpMessage(string email)
    {
        return _fixture.Factory.EmailService.Messages
            .Last(message =>
                message.To == email &&
                message.Subject.Contains("login verification code"));
    }

    private int CountOtpEmailsFor(string email)
    {
        return _fixture.Factory.EmailService.Messages
            .Count(message =>
                message.To == email &&
                message.Subject.Contains("login verification code"));
    }

    private static string ExtractOtp(EmailMessage message)
    {
        var match = Regex.Match(
            message.HtmlBody,
            @"<h1[^>]*>(?<otp>\d{6})</h1>");

        Assert.True(
            match.Success,
            "Six-digit OTP was not found in the email.");

        return match.Groups["otp"].Value;
    }

    private static string CreateTestEmail()
    {
        return $"otp-test-{Guid.NewGuid():N}@mtms.test";
    }
}
