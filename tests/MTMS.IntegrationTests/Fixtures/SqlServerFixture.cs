
using Microsoft.EntityFrameworkCore;
using MTMS.Infrastructure.Data;

namespace MTMS.IntegrationTests.Fixtures;

public class SqlServerFixture : IAsyncLifetime
{
    private const string ConnectionString =
        "Server=LAPTOP-DJ8RASJB\\SQLEXPRESS;" +
        "Database=MTMSIntegrationTestsDB;" +
        "Trusted_Connection=True;" +
        "TrustServerCertificate=True;" +
        "MultipleActiveResultSets=True";

    public MTMSDbContext Context { get; private set; } = null!;

    public MTMSDbContext CreateNewContext()
    {
        var options = new DbContextOptionsBuilder<MTMSDbContext>()
            .UseSqlServer(ConnectionString)
            .Options;

        return new MTMSDbContext(options);
    }

    public async Task InitializeAsync()
    {
        Context = CreateNewContext();

        await Context.Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        await Context.DisposeAsync();
    }
}
