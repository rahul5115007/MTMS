using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MTMS.Infrastructure.Data;
using MTMS.IntegrationTests.Factories;

namespace MTMS.IntegrationTests.Fixtures;

public class MTMSApiTestFixture : IAsyncLifetime
{
    private const string ConnectionString =
        "Server=LAPTOP-DJ8RASJB\\SQLEXPRESS;" +
        "Database=MTMSIntegrationTestsDB;" +
        "Trusted_Connection=True;" +
        "TrustServerCertificate=True;" +
        "MultipleActiveResultSets=True";

    public MTMSApiWebApplicationFactory Factory { get; private set; } = null!;

    public HttpClient Client { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        Factory = new MTMSApiWebApplicationFactory(ConnectionString);

        Client = Factory.CreateClient();

        using var scope = Factory.Services.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<MTMSDbContext>();

        var databaseName = dbContext.Database
            .GetDbConnection().Database;

        if (databaseName != "MTMSIntegrationTestsDB")
        {
            throw new InvalidOperationException(
                "API integration tests must use MTMSIntegrationTestsDB.");
        }

        await dbContext.Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        Client.Dispose();

        await Factory.DisposeAsync();
    }
}