
using Microsoft.EntityFrameworkCore;
using MTMS.Infrastructure.Data;

namespace MTMS.IntegrationTests.Fixtures;

public class SqlServerFixture : IAsyncLifetime
{
    public MTMSDbContext Context { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        var connectionString =
            "Server=LAPTOP-DJ8RASJB\\SQLEXPRESS;" +
            "Database=MTMSIntegrationTestsDB;" +
            "Trusted_Connection=True;" +
            "TrustServerCertificate=True;" +
            "MultipleActiveResultSets=True";

        var options = new DbContextOptionsBuilder<MTMSDbContext>()
            .UseSqlServer(connectionString)
            .Options;

        Context = new MTMSDbContext(options);

        await Context.Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        await Context.DisposeAsync();
    }
}
