using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace ApplyTrack.Api.Tests;

/// <summary>
/// Boots the real API in memory, with its own throwaway SQLite file and test JWT settings.
/// Every factory instance gets a fresh database, so tests never see each other's data.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    public const string TestJwtKey = "integration-test-only-key-not-used-anywhere-else-0123456789";

    private readonly string _databasePath = Path.Combine(Path.GetTempPath(), $"applytrack-tests-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", $"Data Source={_databasePath}");
        builder.UseSetting("Jwt:Key", TestJwtKey);
        builder.UseSetting("Jwt:Issuer", "ApplyTrack.Tests");
        builder.UseSetting("Jwt:Audience", "ApplyTrack.Tests");
        builder.UseSetting("Jwt:ExpiryMinutes", "60");
        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Default"] = $"Data Source={_databasePath}",
                ["Jwt:Key"] = TestJwtKey,
                ["Jwt:Issuer"] = "ApplyTrack.Tests",
                ["Jwt:Audience"] = "ApplyTrack.Tests",
                ["Jwt:ExpiryMinutes"] = "60"
            });
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (!disposing)
        {
            return;
        }

        foreach (var path in new[] { _databasePath, _databasePath + "-wal", _databasePath + "-shm" })
        {
            try
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch (IOException)
            {
                // A leftover temp file is not worth failing a test run over.
            }
        }
    }
}
