
using System.Collections.Concurrent;
using System.Security.Claims;

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;

using MTMS.API;
using MTMS.Application.Interfaces;
using MTMS.Application.Models.Email;

namespace MTMS.IntegrationTests.Factories;

public class MTMSApiWebApplicationFactory
    : WebApplicationFactory<ApiAssemblyMarker>
{
    private readonly string _connectionString;

    private const string TestIssuer = "MTMS.API.Test";
    private const string TestAudience = "MTMS.Client.Test";

    private static readonly byte[] TestKeyBytes =
        Enumerable.Repeat((byte)0x42, 64).ToArray();

    private static readonly byte[] TestOtpKeyBytes =
        Enumerable.Repeat((byte)0x35, 32).ToArray();

    private static string TestSecret =>
        Convert.ToBase64String(TestKeyBytes);

    private static string TestOtpHashingKey =>
        Convert.ToBase64String(TestOtpKeyBytes);

    public FakeEmailService EmailService { get; } = new();

    public MTMSApiWebApplicationFactory(string connectionString)
    {
        _connectionString = connectionString;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        builder.UseSetting("DetailedErrors", "true");

        builder.ConfigureAppConfiguration((context, configuration) =>
        {
            var settings = new Dictionary<string, string?>
            {
                ["ConnectionStrings:MTMSConnection"] = _connectionString,

                ["JwtSettings:Issuer"] = TestIssuer,
                ["JwtSettings:Audience"] = TestAudience,
                ["JwtSettings:SecretKey"] = TestSecret,
                ["JwtSettings:AccessTokenExpirationMinutes"] = "15",
                ["JwtSettings:RefreshTokenExpirationDays"] = "7",

                ["ApiSettings:PublicBaseUrl"] = "http://localhost:5215",

                ["EmailOtpSettings:Length"] = "6",
                ["EmailOtpSettings:ExpiryMinutes"] = "5",
                ["EmailOtpSettings:MaxAttempts"] = "5",
                ["EmailOtpSettings:ResendCooldownSeconds"] = "60",
                ["EmailOtpSettings:HashingKey"] = TestOtpHashingKey
            };

            configuration.AddInMemoryCollection(settings);
        });

        builder.ConfigureTestServices(services =>
        {
            services.AddLogging(logging =>
            {
                logging.SetMinimumLevel(LogLevel.Debug);
                logging.AddConsole();
            });

            services.PostConfigure<JwtBearerOptions>(
                JwtBearerDefaults.AuthenticationScheme,
                options =>
                {
                    options.TokenValidationParameters =
                        new TokenValidationParameters
                        {
                            ValidateIssuer = true,
                            ValidIssuer = TestIssuer,

                            ValidateAudience = true,
                            ValidAudience = TestAudience,

                            ValidateIssuerSigningKey = true,
                            IssuerSigningKey =
                                new SymmetricSecurityKey(TestKeyBytes),

                            ValidateLifetime = true,
                            RequireExpirationTime = true,

                            ClockSkew = TimeSpan.FromSeconds(30),

                            NameClaimType = ClaimTypes.NameIdentifier,
                            RoleClaimType = ClaimTypes.Role
                        };
                });

            // Replace real SMTP with a test-only email service.
            services.RemoveAll<IEmailService>();

            services.AddSingleton(EmailService);

            services.AddSingleton<IEmailService>(
                provider => provider.GetRequiredService<FakeEmailService>());
        });
    }
}

public sealed class FakeEmailService : IEmailService
{
    private readonly ConcurrentQueue<EmailMessage> _messages = new();

    public IReadOnlyCollection<EmailMessage> Messages =>
        _messages.ToArray();

    public Task SendEmailAsync(
        EmailMessage message,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        _messages.Enqueue(message);

        return Task.CompletedTask;
    }
}
