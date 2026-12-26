
using System.Security.Claims;

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

using MTMS.API;

namespace MTMS.IntegrationTests.Factories;

public class MTMSApiWebApplicationFactory
    : WebApplicationFactory<ApiAssemblyMarker>
{
    private readonly string _connectionString;

    private const string TestIssuer = "MTMS.API.Test";
    private const string TestAudience = "MTMS.Client.Test";

    private static readonly byte[] TestKeyBytes =
        Enumerable.Repeat((byte)0x42, 64).ToArray();

    private static string TestSecret =>
        Convert.ToBase64String(TestKeyBytes);

    public MTMSApiWebApplicationFactory(
        string connectionString)
    {
        _connectionString = connectionString;
    }

    protected override void ConfigureWebHost(
        IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        // Configure test application settings.
        builder.ConfigureAppConfiguration(
            (context, configuration) =>
            {
                var settings = new Dictionary<string, string?>
                {
                    ["ConnectionStrings:MTMSConnection"] =
                        _connectionString,

                    ["JwtSettings:Issuer"] =
                        TestIssuer,

                    ["JwtSettings:Audience"] =
                        TestAudience,

                    ["JwtSettings:SecretKey"] =
                        TestSecret,

                    ["JwtSettings:AccessTokenExpirationMinutes"] =
                        "15",

                    ["JwtSettings:RefreshTokenExpirationDays"] =
                        "7"
                };

                configuration.AddInMemoryCollection(settings);
            });

        // Explicitly configure JWT validation for the test server.
        builder.ConfigureTestServices(services =>
        {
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

                            NameClaimType =
                                ClaimTypes.NameIdentifier,

                            RoleClaimType =
                                ClaimTypes.Role
                        };
                });
        });
    }
}
