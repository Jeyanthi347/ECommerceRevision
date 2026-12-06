
using ECommerceRevision_API.Data;
using Microsoft.EntityFrameworkCore;

namespace ECommerceRevision_Tests;

public class UnitTest1
{
    private const string ConnectionString =
        "Server=JEYANTHI\\SQLEXPRESS;Database=master;Trusted_Connection=True;TrustServerCertificate=True;";

    [Fact]
    public void DbContext_ShouldUseSqlServerProvider()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer(ConnectionString)
            .Options;

        // Act
        using var context = new ApplicationDbContext(options);

        // Assert
        Assert.Equal(
            "Microsoft.EntityFrameworkCore.SqlServer",
            context.Database.ProviderName);
    }

    [Fact]
    public async Task DbContext_ShouldConnectToSqlServer()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer(ConnectionString)
            .Options;

        using var context = new ApplicationDbContext(options);

        // Act
        bool canConnect = await context.Database.CanConnectAsync();

        // Assert
        Assert.True(canConnect);
    }
}
