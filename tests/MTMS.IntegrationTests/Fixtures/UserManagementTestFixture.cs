
using Microsoft.EntityFrameworkCore;
using MTMS.Infrastructure.Data;
using MTMS.IntegrationTests.Factories;

namespace MTMS.IntegrationTests.Fixtures;

public class UserManagementTestFixture : IAsyncLifetime
{
    public const string ConnectionString =
        "Server=LAPTOP-DJ8RASJB\\SQLEXPRESS;" +
        "Database=MTMSIntegrationTestsDB;" +
        "Trusted_Connection=True;" +
        "TrustServerCertificate=True;" +
        "MultipleActiveResultSets=True";

    public UserManagementWebApplicationFactory Factory { get; private set; }
        = null!;

    public HttpClient Client { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        var options = new DbContextOptionsBuilder<MTMSDbContext>()
            .UseSqlServer(ConnectionString)
            .Options;

        await using (var context = new MTMSDbContext(options))
        {
            await context.Database.MigrateAsync();
        }

        Factory = new UserManagementWebApplicationFactory(ConnectionString);

        Client = Factory.CreateClient(
            new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
            {
                AllowAutoRedirect = false
            });
    }

    public HttpClient CreateAuthenticatedClient(
        string userId,
        string email,
        string role)
    {
        var client = Factory.CreateClient(
            new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
            {
                AllowAutoRedirect = false
            });

        client.DefaultRequestHeaders.Add("X-Test-UserId", userId);
        client.DefaultRequestHeaders.Add("X-Test-Email", email);
        client.DefaultRequestHeaders.Add("X-Test-Role", role);

        return client;
    }

    public async Task DisposeAsync()
    {
        Client?.Dispose();

        if (Factory != null)
            await Factory.DisposeAsync();
    }
}
