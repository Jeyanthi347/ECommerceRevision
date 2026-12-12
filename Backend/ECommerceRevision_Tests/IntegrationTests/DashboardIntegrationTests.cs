
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

using ECommerceRevision_API.Data;
using ECommerceRevision_API.DTOs.Auth;
using ECommerceRevision_API.DTOs.Cart;
using ECommerceRevision_API.DTOs.Dashboard;
using ECommerceRevision_API.DTOs.Order;
using ECommerceRevision_API.Models;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ECommerceRevision_Tests.IntegrationTests;

public class DashboardIntegrationTests
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public DashboardIntegrationTests(
        CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    private static string GenerateEmail()
    {
        return $"dashboard_{Guid.NewGuid():N}@test.com";
    }

    private static string GenerateSku()
    {
        return $"DASH-{Guid.NewGuid():N}"[..20];
    }

    // Register a customer and return the JWT.
    private async Task<string> GetCustomerTokenAsync()
    {
        var dto = new RegisterDto
        {
            FullName = "Dashboard Integration Customer",
            Email = GenerateEmail(),
            Password = "Customer@12345"
        };

        var response = await _client.PostAsJsonAsync(
            "/api/auth/register",
            dto);

        response.EnsureSuccessStatusCode();

        var result = await response.Content
            .ReadFromJsonAsync<AuthResponseDto>();

        Assert.NotNull(result);
        Assert.Contains("Customer", result.Roles);

        return result.AccessToken;
    }

    // Login with the seeded Admin account.
    private async Task<string> GetAdminTokenAsync()
    {
        var dto = new LoginDto
        {
            Email = "admin.integration@test.com",
            Password = "TestAdmin@12345"
        };

        var response = await _client.PostAsJsonAsync(
            "/api/auth/login",
            dto);

        response.EnsureSuccessStatusCode();

        var result = await response.Content
            .ReadFromJsonAsync<AuthResponseDto>();

        Assert.NotNull(result);
        Assert.Contains("Admin", result.Roles);

        return result.AccessToken;
    }

    // Create an authenticated HTTP request.
    private static HttpRequestMessage CreateRequest(
        HttpMethod method,
        string url,
        string token)
    {
        var request = new HttpRequestMessage(method, url);

        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        return request;
    }

    // Create a product and matching Inventory record.
    private async Task<int> CreateProductAsync(
        int stockQuantity = 10,
        int reorderLevel = 5,
        decimal price = 1000)
    {
        using var scope = _factory.Services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var category = new Category
        {
            CategoryName = $"Dashboard-{Guid.NewGuid():N}"[..20],
            Description = "Dashboard integration test category"
        };

        var product = new Product
        {
            ProductName = "Dashboard Integration Product",
            Description = "Product for dashboard integration tests",
            SKU = GenerateSku(),
            Price = price,
            StockQuantity = stockQuantity,
            Category = category,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            Inventory = new Inventory
            {
                AvailableStock = stockQuantity,
                ReorderLevel = reorderLevel,
                LastUpdated = DateTime.UtcNow
            }
        };

        context.Products.Add(product);

        await context.SaveChangesAsync();

        return product.ProductId;
    }

    // Create a successful online order for sales statistics.
    private async Task<OrderResponseDto> CreateSuccessfulOrderAsync()
    {
        var customerToken = await GetCustomerTokenAsync();

        int productId = await CreateProductAsync(
            stockQuantity: 10,
            price: 1500);

        var cartDto = new AddToCartDto
        {
            ProductId = productId,
            Quantity = 2
        };

        using (var cartRequest = CreateRequest(
            HttpMethod.Post,
            "/api/cart/items",
            customerToken))
        {
            cartRequest.Content = JsonContent.Create(cartDto);

            var cartResponse = await _client.SendAsync(cartRequest);

            Assert.Equal(
                HttpStatusCode.OK,
                cartResponse.StatusCode);
        }

        var checkoutDto = new CheckoutRequestDto
        {
            DeliveryAddress =
                "123 Dashboard Test Street, Chennai, Tamil Nadu",
            PaymentMethod = "UPI"
        };

        using var checkoutRequest = CreateRequest(
            HttpMethod.Post,
            "/api/orders/checkout",
            customerToken);

        checkoutRequest.Content = JsonContent.Create(checkoutDto);

        var checkoutResponse =
            await _client.SendAsync(checkoutRequest);

        Assert.Equal(
            HttpStatusCode.Created,
            checkoutResponse.StatusCode);

        var order = await checkoutResponse.Content
            .ReadFromJsonAsync<OrderResponseDto>();

        Assert.NotNull(order);

        return order;
    }

    // Test 1: Admin can retrieve the dashboard summary.
    [Fact]
    public async Task GetSummary_WithAdminToken_ReturnsSummary()
    {
        var token = await GetAdminTokenAsync();

        using var request = CreateRequest(
            HttpMethod.Get,
            "/api/dashboard/summary",
            token);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var summary = await response.Content
            .ReadFromJsonAsync<DashboardSummaryDto>();

        Assert.NotNull(summary);

        Assert.True(summary.TotalSales >= 0);
        Assert.True(summary.TotalOrders >= 0);
        Assert.True(summary.TotalProducts >= 0);
        Assert.True(summary.TotalCustomers >= 0);
    }

    // Test 2: Summary reflects a newly created product.
    [Fact]
    public async Task GetSummary_AfterCreatingProduct_IncludesProduct()
    {
        var token = await GetAdminTokenAsync();

        int productsBefore;

        using (var scope = _factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            productsBefore = await context.Products.CountAsync();
        }

        await CreateProductAsync();

        using var request = CreateRequest(
            HttpMethod.Get,
            "/api/dashboard/summary",
            token);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var summary = await response.Content
            .ReadFromJsonAsync<DashboardSummaryDto>();

        Assert.NotNull(summary);
        Assert.Equal(productsBefore + 1, summary.TotalProducts);
    }

    // Test 3: Admin can retrieve daily sales statistics.
    [Fact]
    public async Task GetSalesStatistics_WithAdminToken_ReturnsStatistics()
    {
        var token = await GetAdminTokenAsync();

        await CreateSuccessfulOrderAsync();

        using var request = CreateRequest(
            HttpMethod.Get,
            "/api/dashboard/statistics/sales",
            token);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var statistics = await response.Content
            .ReadFromJsonAsync<List<SalesStatisticsDto>>();

        Assert.NotNull(statistics);
        Assert.NotEmpty(statistics);

        Assert.Contains(
            statistics,
            item => item.TotalSales >= 3000 &&
                    item.TotalOrders >= 1);
    }

    // Test 4: Admin can retrieve order status statistics.
    [Fact]
    public async Task GetOrderStatusSummary_WithAdminToken_ReturnsStatistics()
    {
        var token = await GetAdminTokenAsync();

        var order = await CreateSuccessfulOrderAsync();

        using var request = CreateRequest(
            HttpMethod.Get,
            "/api/dashboard/statistics/orders",
            token);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var statistics = await response.Content
            .ReadFromJsonAsync<List<OrderStatusSummaryDto>>();

        Assert.NotNull(statistics);

        var pendingSummary = Assert.Single(
            statistics,
            item => item.OrderStatus == "Pending");

        Assert.True(pendingSummary.OrderCount >= 1);
        Assert.True(pendingSummary.TotalAmount >= order.TotalAmount);
    }

    // Test 5: Admin can retrieve the low-stock report.
    [Fact]
    public async Task GetLowStockReport_WithAdminToken_ReturnsLowStockProducts()
    {
        var token = await GetAdminTokenAsync();

        int productId = await CreateProductAsync(
            stockQuantity: 3,
            reorderLevel: 5);

        using var request = CreateRequest(
            HttpMethod.Get,
            "/api/dashboard/reports/low-stock",
            token);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var report = await response.Content
            .ReadFromJsonAsync<List<LowStockReportDto>>();

        Assert.NotNull(report);

        var item = Assert.Single(
            report,
            entry => entry.ProductId == productId);

        Assert.Equal(3, item.AvailableStock);
        Assert.Equal(5, item.ReorderLevel);
    }

    // Test 6: Products with zero stock are not included
    // in the low-stock report.
    [Fact]
    public async Task GetLowStockReport_ExcludesOutOfStockProducts()
    {
        var token = await GetAdminTokenAsync();

        int productId = await CreateProductAsync(
            stockQuantity: 0,
            reorderLevel: 5);

        using var request = CreateRequest(
            HttpMethod.Get,
            "/api/dashboard/reports/low-stock",
            token);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var report = await response.Content
            .ReadFromJsonAsync<List<LowStockReportDto>>();

        Assert.NotNull(report);

        Assert.DoesNotContain(
            report,
            item => item.ProductId == productId);
    }

    // Test 7: Unauthenticated users cannot access the dashboard.
    [Fact]
    public async Task GetSummary_WithoutToken_ReturnsUnauthorized()
    {
        var response = await _client.GetAsync(
            "/api/dashboard/summary");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    // Test 8: Customers cannot access the Admin dashboard.
    [Fact]
    public async Task GetSummary_WithCustomerToken_ReturnsForbidden()
    {
        var token = await GetCustomerTokenAsync();

        using var request = CreateRequest(
            HttpMethod.Get,
            "/api/dashboard/summary",
            token);

        var response = await _client.SendAsync(request);

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    // Test 9: Customers cannot access sales statistics.
    [Fact]
    public async Task GetSalesStatistics_WithCustomerToken_ReturnsForbidden()
    {
        var token = await GetCustomerTokenAsync();

        using var request = CreateRequest(
            HttpMethod.Get,
            "/api/dashboard/statistics/sales",
            token);

        var response = await _client.SendAsync(request);

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    // Test 10: Customers cannot access the low-stock report.
    [Fact]
    public async Task GetLowStockReport_WithCustomerToken_ReturnsForbidden()
    {
        var token = await GetCustomerTokenAsync();

        using var request = CreateRequest(
            HttpMethod.Get,
            "/api/dashboard/reports/low-stock",
            token);

        var response = await _client.SendAsync(request);

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }
}
