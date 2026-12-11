
using ECommerceRevision_API.DTOs.Dashboard;
using ECommerceRevision_API.DTOs.Inventory;
using ECommerceRevision_API.Services.Interfaces;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using System.Net;
using System.Net.Http.Headers;


namespace ECommerceRevision_Tests.AuthenticationTests;

public class AdminApiAuthorizationTests : IDisposable
{
    private readonly Mock<IDashboardService> _dashboardServiceMock;
    private readonly Mock<IInventoryService> _inventoryServiceMock;

    private readonly TestServer _server;
    private readonly HttpClient _client;

    public AdminApiAuthorizationTests()
    {
        _dashboardServiceMock = new Mock<IDashboardService>();
        _inventoryServiceMock = new Mock<IInventoryService>();

        // Configure Dashboard service responses.
        _dashboardServiceMock
            .Setup(service => service.GetSummaryAsync())
            .ReturnsAsync(new DashboardSummaryDto());

        _dashboardServiceMock
            .Setup(service => service.GetSalesStatisticsAsync())
            .ReturnsAsync(new List<SalesStatisticsDto>());

        _dashboardServiceMock
            .Setup(service => service.GetOrderStatusSummaryAsync())
            .ReturnsAsync(new List<OrderStatusSummaryDto>());

        _dashboardServiceMock
            .Setup(service => service.GetLowStockReportAsync())
            .ReturnsAsync(new List<LowStockReportDto>());

        // Configure Inventory service responses.
        _inventoryServiceMock
            .Setup(service => service.GetAllAsync())
            .ReturnsAsync(new List<InventoryResponseDto>());

        var builder = new WebHostBuilder()
            .ConfigureServices(services =>
            {
                services.AddRouting();

                services.AddControllers()
                    .AddApplicationPart(
                        typeof(ECommerceRevision_API.Controllers.DashboardController).Assembly);

                services.AddSingleton(_dashboardServiceMock.Object);
                services.AddSingleton(_inventoryServiceMock.Object);

                services
                    .AddAuthentication("Test")
                    .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(
                        "Test",
                        options => { });

                services.AddAuthorization();
            })
            .Configure(app =>
            {
                app.UseRouting();

                app.UseAuthentication();
                app.UseAuthorization();

                app.UseEndpoints(endpoints =>
                {
                    endpoints.MapControllers();
                });
            });

        _server = new TestServer(builder);
        _client = _server.CreateClient();
    }

    // Test 1: Dashboard access without authentication.
    [Fact]
    public async Task GetDashboardSummary_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Act
        var response = await _client.GetAsync(
            "/api/dashboard/summary");

        // Assert
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    // Test 2: Customer cannot access Dashboard.
    [Fact]
    public async Task GetDashboardSummary_AsCustomer_ReturnsForbidden()
    {
        // Arrange
        SetUserRole("Customer");

        // Act
        var response = await _client.GetAsync(
            "/api/dashboard/summary");

        // Assert
        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    // Test 3: Admin can access Dashboard.
    [Fact]
    public async Task GetDashboardSummary_AsAdmin_ReturnsOk()
    {
        // Arrange
        SetUserRole("Admin");

        // Act
        var response = await _client.GetAsync(
            "/api/dashboard/summary");

        // Assert
        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);
    }

    // Test 4: Inventory access without authentication.
    [Fact]
    public async Task GetInventory_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Act
        var response = await _client.GetAsync(
            "/api/inventory");

        // Assert
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    // Test 5: Customer cannot access Inventory.
    [Fact]
    public async Task GetInventory_AsCustomer_ReturnsForbidden()
    {
        // Arrange
        SetUserRole("Customer");

        // Act
        var response = await _client.GetAsync(
            "/api/inventory");

        // Assert
        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    // Test 6: Admin can access Inventory.
    [Fact]
    public async Task GetInventory_AsAdmin_ReturnsOk()
    {
        // Arrange
        SetUserRole("Admin");

        // Act
        var response = await _client.GetAsync(
            "/api/inventory");

        // Assert
        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);
    }

    // Set the role for the test request.
    private void SetUserRole(string role)
    {
        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Test", role);
    }

    public void Dispose()
    {
        _client.Dispose();
        _server.Dispose();
    }
}
