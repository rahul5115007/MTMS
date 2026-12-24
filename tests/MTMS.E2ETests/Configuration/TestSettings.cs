
using Microsoft.Extensions.Configuration;

namespace MTMS.E2ETests.Configuration;

public static class TestSettings
{
    public static IConfiguration Load()
    {
        return new ConfigurationBuilder()
            .AddUserSecrets(typeof(TestSettings).Assembly)
            .AddEnvironmentVariables()
            .Build();
    }
}
