
using ECommerceRevision_API.Data;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ECommerceRevision_Tests.IntegrationTests;

public class CustomWebApplicationFactory
    : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _connection;

    // Keep previous environment values so they can be restored.
    private readonly Dictionary<string, string?> _previousSettings = new();

    // Test-only configuration.
    private readonly Dictionary<string, string> _testSettings = new()
    {
        ["Jwt__Key"] =
            "TrendoraIntegrationTestKey_2026_12_12_123456789",

        ["Jwt__Issuer"] = "TrendoraAPI",

        ["Jwt__Audience"] = "TrendoraAngular",

        ["Jwt__ExpiryInMinutes"] = "60",

        ["AdminUser__Email"] =
            "admin.integration@test.com",

        ["AdminUser__FullName"] =
            "Integration Test Admin",

        ["AdminUser__Password"] =
            "TestAdmin@12345"
    };

    public CustomWebApplicationFactory()
    {
        // Set test configuration BEFORE the API starts.
        foreach (var setting in _testSettings)
        {
            _previousSettings[setting.Key] =
                Environment.GetEnvironmentVariable(setting.Key);

            Environment.SetEnvironmentVariable(
                setting.Key,
                setting.Value);
        }

        // Create an isolated SQLite in-memory database.
        _connection = new SqliteConnection(
            "Data Source=:memory:");

        _connection.Open();
    }

    protected override void ConfigureWebHost(
        IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureServices(services =>
        {
            // Remove SQL Server DbContext registration.
            services.RemoveAll<ApplicationDbContext>();

            // Remove existing DbContext options.
            services.RemoveAll<
                DbContextOptions<ApplicationDbContext>>();

            // Remove existing EF Core provider configuration.
            services.RemoveAll<
                IDbContextOptionsConfiguration<ApplicationDbContext>>();

            // Register SQLite for integration tests.
            services.AddDbContext<ApplicationDbContext>(
                options =>
                {
                    options.UseSqlite(_connection);
                });
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing)
        {
            _connection.Dispose();

            // Restore the original environment variables.
            foreach (var setting in _previousSettings)
            {
                Environment.SetEnvironmentVariable(
                    setting.Key,
                    setting.Value);
            }
        }
    }
}
