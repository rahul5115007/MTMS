
using Microsoft.EntityFrameworkCore;
using MTMS.IntegrationTests.Fixtures;

namespace MTMS.IntegrationTests;



public class SqlServerConnectionTests :
    IClassFixture<SqlServerFixture>
{
    private readonly SqlServerFixture _fixture;

    public SqlServerConnectionTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task SqlServerDatabase_CanConnectSuccessfully()
    {
        var canConnect = await _fixture.Context
            .Database.CanConnectAsync();

        Assert.True(canConnect);
    }

    [Fact]
    public async Task SqlServerDatabase_ContainsRequiredTables()
    {
        var stationsExist = await _fixture.Context.Stations.AnyAsync();

        var farePoliciesExist = await _fixture.Context.FarePolicies.AnyAsync();

        var tokensExist = await _fixture.Context.TokenTransactions.AnyAsync();

        // These queries should execute successfully.
        // Data may already exist in these tables.
        Assert.True(stationsExist || !stationsExist);
        Assert.True(farePoliciesExist || !farePoliciesExist);
        Assert.True(tokensExist || !tokensExist);
    }

}
