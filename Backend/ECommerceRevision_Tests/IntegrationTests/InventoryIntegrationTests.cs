
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

using ECommerceRevision_API.Data;
using ECommerceRevision_API.DTOs.Auth;
using ECommerceRevision_API.DTOs.Inventory;
using ECommerceRevision_API.Models;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ECommerceRevision_Tests.IntegrationTests;

public class InventoryIntegrationTests
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public InventoryIntegrationTests(
        CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    private static string GenerateEmail()
    {
        return $"inventory_{Guid.NewGuid():N}@test.com";
    }

    private static string GenerateSku()
    {
        return $"INV-{Guid.NewGuid():N}"[..20];
    }

    // Register a customer and return the JWT.
    private async Task<string> GetCustomerTokenAsync()
    {
        var dto = new RegisterDto
        {
            FullName = "Inventory Integration Customer",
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

    // Login with the integration-test Admin account.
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

    // Create a category, product and matching Inventory record.
    private async Task<int> CreateProductAsync(
        int stockQuantity = 10,
        int reorderLevel = 5)
    {
        using var scope = _factory.Services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var category = new Category
        {
            CategoryName = $"Inventory-{Guid.NewGuid():N}"[..20],
            Description = "Inventory integration test category"
        };

        var product = new Product
        {
            ProductName = "Inventory Integration Product",
            Description = "Product for inventory integration tests",
            SKU = GenerateSku(),
            Price = 1000,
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

    // Test 1: Admin can retrieve all inventory records.
    [Fact]
    public async Task GetAll_WithAdminToken_ReturnsInventory()
    {
        var token = await GetAdminTokenAsync();

        await CreateProductAsync();

        using var request = CreateRequest(
            HttpMethod.Get,
            "/api/inventory",
            token);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var inventories = await response.Content
            .ReadFromJsonAsync<List<InventoryResponseDto>>();

        Assert.NotNull(inventories);
        Assert.NotEmpty(inventories);
    }

    // Test 2: Admin can retrieve inventory by Inventory ID.
    [Fact]
    public async Task GetById_WithValidId_ReturnsInventory()
    {
        var token = await GetAdminTokenAsync();

        int productId = await CreateProductAsync();

        int inventoryId;

        using (var scope = _factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            inventoryId = await context.Inventories
                .Where(item => item.ProductId == productId)
                .Select(item => item.InventoryId)
                .FirstAsync();
        }

        using var request = CreateRequest(
            HttpMethod.Get,
            $"/api/inventory/{inventoryId}",
            token);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var inventory = await response.Content
            .ReadFromJsonAsync<InventoryResponseDto>();

        Assert.NotNull(inventory);
        Assert.Equal(inventoryId, inventory.InventoryId);
        Assert.Equal(productId, inventory.ProductId);
        Assert.Equal(10, inventory.AvailableStock);
    }

    // Test 3: Missing inventory returns 404.
    [Fact]
    public async Task GetById_WithMissingId_ReturnsNotFound()
    {
        var token = await GetAdminTokenAsync();

        using var request = CreateRequest(
            HttpMethod.Get,
            "/api/inventory/999999",
            token);

        var response = await _client.SendAsync(request);

        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    // Test 4: Invalid inventory ID returns 400.
    [Fact]
    public async Task GetById_WithInvalidId_ReturnsBadRequest()
    {
        var token = await GetAdminTokenAsync();

        using var request = CreateRequest(
            HttpMethod.Get,
            "/api/inventory/0",
            token);

        var response = await _client.SendAsync(request);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    // Test 5: Low-stock endpoint returns products
    // whose stock is above zero and at or below reorder level.
    [Fact]
    public async Task GetLowStock_ReturnsLowStockInventory()
    {
        var token = await GetAdminTokenAsync();

        int productId = await CreateProductAsync(
            stockQuantity: 3,
            reorderLevel: 5);

        using var request = CreateRequest(
            HttpMethod.Get,
            "/api/inventory/low-stock",
            token);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var inventories = await response.Content
            .ReadFromJsonAsync<List<InventoryResponseDto>>();

        Assert.NotNull(inventories);

        var inventory = Assert.Single(
            inventories,
            item => item.ProductId == productId);

        Assert.Equal(3, inventory.AvailableStock);
        Assert.True(inventory.IsLowStock);
        Assert.False(inventory.IsOutOfStock);
    }

    // Test 6: Out-of-stock endpoint returns products
    // whose available stock is zero.
    [Fact]
    public async Task GetOutOfStock_ReturnsOutOfStockInventory()
    {
        var token = await GetAdminTokenAsync();

        int productId = await CreateProductAsync(
            stockQuantity: 0,
            reorderLevel: 5);

        using var request = CreateRequest(
            HttpMethod.Get,
            "/api/inventory/out-of-stock",
            token);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var inventories = await response.Content
            .ReadFromJsonAsync<List<InventoryResponseDto>>();

        Assert.NotNull(inventories);

        var inventory = Assert.Single(
            inventories,
            item => item.ProductId == productId);

        Assert.Equal(0, inventory.AvailableStock);
        Assert.True(inventory.IsOutOfStock);
        Assert.False(inventory.IsLowStock);
    }

    // Test 7: Admin can increase stock.
    [Fact]
    public async Task AdjustStock_WithPositiveQuantity_IncreasesStock()
    {
        var token = await GetAdminTokenAsync();

        int productId = await CreateProductAsync(stockQuantity: 10);

        var dto = new
        {
            Quantity = 5,
            Reason = "New stock received"
        };

        using var request = CreateRequest(
            HttpMethod.Put,
            $"/api/inventory/{productId}/adjust-stock",
            token);

        request.Content = JsonContent.Create(dto);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var scope = _factory.Services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var product = await context.Products
            .Include(item => item.Inventory)
            .FirstAsync(item => item.ProductId == productId);

        Assert.Equal(15, product.StockQuantity);
        Assert.Equal(15, product.Inventory.AvailableStock);
    }

    // Test 8: Admin can decrease stock.
    [Fact]
    public async Task AdjustStock_WithNegativeQuantity_DecreasesStock()
    {
        var token = await GetAdminTokenAsync();

        int productId = await CreateProductAsync(stockQuantity: 10);

        var dto = new
        {
            Quantity = -3,
            Reason = "Damaged stock"
        };

        using var request = CreateRequest(
            HttpMethod.Put,
            $"/api/inventory/{productId}/adjust-stock",
            token);

        request.Content = JsonContent.Create(dto);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var scope = _factory.Services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var product = await context.Products
            .Include(item => item.Inventory)
            .FirstAsync(item => item.ProductId == productId);

        Assert.Equal(7, product.StockQuantity);
        Assert.Equal(7, product.Inventory.AvailableStock);
    }

    // Test 9: Stock cannot become negative.
    [Fact]
    public async Task AdjustStock_WithInsufficientStock_ReturnsBadRequest()
    {
        var token = await GetAdminTokenAsync();

        int productId = await CreateProductAsync(stockQuantity: 5);

        var dto = new
        {
            Quantity = -10,
            Reason = "Invalid stock removal"
        };

        using var request = CreateRequest(
            HttpMethod.Put,
            $"/api/inventory/{productId}/adjust-stock",
            token);

        request.Content = JsonContent.Create(dto);

        var response = await _client.SendAsync(request);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);

        using var scope = _factory.Services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var product = await context.Products
            .Include(item => item.Inventory)
            .FirstAsync(item => item.ProductId == productId);

        Assert.Equal(5, product.StockQuantity);
        Assert.Equal(5, product.Inventory.AvailableStock);
    }

    // Test 10: Zero stock adjustment is rejected.
    [Fact]
    public async Task AdjustStock_WithZeroQuantity_ReturnsBadRequest()
    {
        var token = await GetAdminTokenAsync();

        int productId = await CreateProductAsync();

        var dto = new
        {
            Quantity = 0,
            Reason = "Invalid adjustment"
        };

        using var request = CreateRequest(
            HttpMethod.Put,
            $"/api/inventory/{productId}/adjust-stock",
            token);

        request.Content = JsonContent.Create(dto);

        var response = await _client.SendAsync(request);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    // Test 11: Missing inventory returns 404.
    [Fact]
    public async Task AdjustStock_WithMissingProduct_ReturnsNotFound()
    {
        var token = await GetAdminTokenAsync();

        var dto = new
        {
            Quantity = 5,
            Reason = "New stock"
        };

        using var request = CreateRequest(
            HttpMethod.Put,
            "/api/inventory/999999/adjust-stock",
            token);

        request.Content = JsonContent.Create(dto);

        var response = await _client.SendAsync(request);

        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    // Test 12: Stock adjustment cannot exceed Int32.MaxValue.
    [Fact]
    public async Task AdjustStock_WithOverflowQuantity_ReturnsBadRequest()
    {
        var token = await GetAdminTokenAsync();

        int productId = await CreateProductAsync(
            stockQuantity: int.MaxValue,
            reorderLevel: 5);

        var dto = new
        {
            Quantity = 1,
            Reason = "Overflow test"
        };

        using var request = CreateRequest(
            HttpMethod.Put,
            $"/api/inventory/{productId}/adjust-stock",
            token);

        request.Content = JsonContent.Create(dto);

        var response = await _client.SendAsync(request);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);

        using var scope = _factory.Services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var product = await context.Products
            .Include(item => item.Inventory)
            .FirstAsync(item => item.ProductId == productId);

        Assert.Equal(int.MaxValue, product.StockQuantity);
        Assert.Equal(int.MaxValue, product.Inventory.AvailableStock);
    }

    // Test 13: Unauthenticated users cannot access inventory.
    [Fact]
    public async Task GetAll_WithoutToken_ReturnsUnauthorized()
    {
        var response = await _client.GetAsync("/api/inventory");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    // Test 14: Customers cannot access Admin-only inventory.
    [Fact]
    public async Task GetAll_WithCustomerToken_ReturnsForbidden()
    {
        var token = await GetCustomerTokenAsync();

        using var request = CreateRequest(
            HttpMethod.Get,
            "/api/inventory",
            token);

        var response = await _client.SendAsync(request);

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    // Test 15: Customers cannot adjust stock.
    [Fact]
    public async Task AdjustStock_WithCustomerToken_ReturnsForbidden()
    {
        var token = await GetCustomerTokenAsync();

        int productId = await CreateProductAsync();

        var dto = new
        {
            Quantity = 5,
            Reason = "Customer stock adjustment"
        };

        using var request = CreateRequest(
            HttpMethod.Put,
            $"/api/inventory/{productId}/adjust-stock",
            token);

        request.Content = JsonContent.Create(dto);

        var response = await _client.SendAsync(request);

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }
}
