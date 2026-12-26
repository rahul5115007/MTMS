using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.AspNetCore.Antiforgery;
using MTMS.IntegrationTests.Authentication;
using MTMS.Web;

namespace MTMS.IntegrationTests.Factories;

public class UserManagementWebApplicationFactory
    : WebApplicationFactory<WebAssemblyMarker>
{
    private readonly string _connectionString;

    public UserManagementWebApplicationFactory(string connectionString)
    {
        _connectionString = connectionString;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((context, configuration) =>
        {
            configuration.AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["ConnectionStrings:MTMSConnection"] = _connectionString,

                    ["InitialAdmin:Email"] = "admin.integration@mtms.test",
                    ["InitialAdmin:Password"] = "Admin@Test123!",

                    ["InitialOperator:Email"] = "operator.integration@mtms.test",
                    ["InitialOperator:Password"] = "Operator@Test123!"
                });
        });

        builder.ConfigureTestServices(services =>
        {
            services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme =
                    TestAuthenticationHandler.SchemeName;

                options.DefaultChallengeScheme =
                    TestAuthenticationHandler.SchemeName;

                options.DefaultForbidScheme =
                    TestAuthenticationHandler.SchemeName;
            })
            .AddScheme<AuthenticationSchemeOptions, TestAuthenticationHandler>(
                TestAuthenticationHandler.SchemeName,
                options => { });

            // Test-only antiforgery bypass.
            services.RemoveAll<IAntiforgery>();
            services.AddSingleton<IAntiforgery, TestAntiforgery>();
        });
    }
}