
using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

using MTMS.Application.Models.Email;
using MTMS.Infrastructure.Identity;
using MTMS.IntegrationTests.Fixtures;

namespace MTMS.IntegrationTests.Auth;

public class EmailAuthenticationIntegrationTests
    : IClassFixture<MTMSApiTestFixture>
{
    private readonly MTMSApiTestFixture _fixture;

    private const string TestPassword = "Api@Test123!";

    public EmailAuthenticationIntegrationTests(
        MTMSApiTestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Register_WithValidDetails_ReturnsAcceptedAndSendsEmail()
    {
        var email = CreateTestEmail();

        var response = await RegisterAsync(email);

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);

        var message = GetConfirmationMessage(email);

        Assert.Contains("Confirm My Email", message.HtmlBody);
        Assert.Contains("confirm-email", message.HtmlBody);
    }

    [Fact]
    public async Task Register_WithExistingEmail_DoesNotCreateAnotherEmail()
    {
        var email = CreateTestEmail();

        var firstResponse = await RegisterAsync(email);

        Assert.Equal(HttpStatusCode.Accepted, firstResponse.StatusCode);

        var initialEmailCount = CountEmailsFor(email);

        var duplicateResponse = await RegisterAsync(email);

        Assert.Equal(HttpStatusCode.Accepted, duplicateResponse.StatusCode);
        Assert.Equal(initialEmailCount, CountEmailsFor(email));
    }

    [Fact]
    public async Task Login_BeforeEmailConfirmation_ReturnsForbidden()
    {
        var email = CreateTestEmail();

        var registrationResponse = await RegisterAsync(email);

        Assert.Equal(
            HttpStatusCode.Accepted,
            registrationResponse.StatusCode);

        var loginResponse = await LoginAsync(email);

        Assert.Equal(
            HttpStatusCode.Forbidden,
            loginResponse.StatusCode);
    }

    [Fact]
    public async Task ConfirmEmail_ThenLogin_ReturnsSuccess()
    {
        var email = CreateTestEmail();

        var registrationResponse = await RegisterAsync(email);

        Assert.Equal(
            HttpStatusCode.Accepted,
            registrationResponse.StatusCode);

        var confirmationPath = GetConfirmationPath(email);

        var confirmationResponse =
            await _fixture.Client.GetAsync(confirmationPath);

        Assert.Equal(
            HttpStatusCode.OK,
            confirmationResponse.StatusCode);

        var loginResponse = await LoginAsync(email);

        Assert.Equal(
            HttpStatusCode.OK,
            loginResponse.StatusCode);
    }

    [Fact]
    public async Task ResendConfirmation_ForUnconfirmedUser_SendsEmail()
    {
        var email = CreateTestEmail();

        var registrationResponse = await RegisterAsync(email);

        Assert.Equal(
            HttpStatusCode.Accepted,
            registrationResponse.StatusCode);

        Assert.Equal(1, CountEmailsFor(email));

        var response = await _fixture.Client.PostAsJsonAsync(
            "/api/v1/auth/resend-confirmation",
            new { Email = email });

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.Equal(2, CountEmailsFor(email));
    }

    [Fact]
    public async Task ResendConfirmation_ForConfirmedUser_DoesNotSendEmail()
    {
        var email = CreateTestEmail();

        var registrationResponse = await RegisterAsync(email);

        Assert.Equal(
            HttpStatusCode.Accepted,
            registrationResponse.StatusCode);

        var confirmationPath = GetConfirmationPath(email);

        var confirmationResponse =
            await _fixture.Client.GetAsync(confirmationPath);

        Assert.Equal(
            HttpStatusCode.OK,
            confirmationResponse.StatusCode);

        var response = await _fixture.Client.PostAsJsonAsync(
            "/api/v1/auth/resend-confirmation",
            new { Email = email });

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.Equal(1, CountEmailsFor(email));
    }

    private async Task<HttpResponseMessage> RegisterAsync(string email)
    {
        await EnsureOperatorRoleExistsAsync();

        return await _fixture.Client.PostAsJsonAsync(
            "/api/v1/auth/register",
            new
            {
                FullName = "MTMS Integration Test User",
                Email = email,
                Password = TestPassword
            });
    }

    private async Task<HttpResponseMessage> LoginAsync(string email)
    {
        return await _fixture.Client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new
            {
                Email = email,
                Password = TestPassword
            });
    }

    private async Task EnsureOperatorRoleExistsAsync()
    {
        using var scope = _fixture.Factory.Services.CreateScope();

        var roleManager = scope.ServiceProvider
            .GetRequiredService<RoleManager<IdentityRole>>();

        if (!await roleManager.RoleExistsAsync("Operator"))
        {
            var result = await roleManager.CreateAsync(
                new IdentityRole("Operator"));

            Assert.True(
                result.Succeeded,
                string.Join("; ", result.Errors.Select(
                    error => error.Description)));
        }
    }

    private EmailMessage GetConfirmationMessage(string email)
    {
        return _fixture.Factory.EmailService.Messages
            .Single(message => message.To == email);
    }

    private int CountEmailsFor(string email)
    {
        return _fixture.Factory.EmailService.Messages
            .Count(message => message.To == email);
    }

    private string GetConfirmationPath(string email)
    {
        var message = GetConfirmationMessage(email);

        var match = Regex.Match(
            message.HtmlBody,
            "href=\"(?<url>[^\"]+)\"");

        Assert.True(
            match.Success,
            "Confirmation URL was not found in the email.");

        var confirmationUri = new Uri(match.Groups["url"].Value);

        return confirmationUri.PathAndQuery;
    }

    private static string CreateTestEmail()
    {
        return $"email-test-{Guid.NewGuid():N}@mtms.test";
    }
}
