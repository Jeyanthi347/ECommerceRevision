
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

using ECommerceRevision_API.Data;
using ECommerceRevision_API.DTOs.Auth;
using ECommerceRevision_API.DTOs.Product;
using ECommerceRevision_API.Models;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ECommerceRevision_Tests.IntegrationTests;

public class ProductIntegrationTests
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public ProductIntegrationTests(
        CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    // Generate unique values to avoid duplicate records.
    private static string GenerateEmail()
    {
        return $"product_test_{Guid.NewGuid():N}@test.com";
    }

    private static string GenerateSku()
    {
        return $"TEST-{Guid.NewGuid():N}"[..20];
    }

    // Seed a category into the integration-test database.
    private async Task<int> CreateCategoryAsync()
    {
        using var scope = _factory.Services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var category = new Category
        {
            CategoryName = $"Category-{Guid.NewGuid():N}"[..20],
            Description = "Product integration test category"
        };

        context.Categories.Add(category);

        await context.SaveChangesAsync();

        return category.CategoryId;
    }

    // Register a customer and return the JWT access token.
    private async Task<string> GetCustomerTokenAsync()
    {
        var registerDto = new RegisterDto
        {
            FullName = "Product Test Customer",
            Email = GenerateEmail(),
            Password = "Customer@12345"
        };

        var response = await _client.PostAsJsonAsync(
            "/api/auth/register",
            registerDto);

        response.EnsureSuccessStatusCode();

        var result = await response.Content
            .ReadFromJsonAsync<AuthResponseDto>();

        Assert.NotNull(result);
        Assert.False(string.IsNullOrWhiteSpace(result.AccessToken));

        return result.AccessToken;
    }

    // Login with the integration-test Admin account.
    private async Task<string> GetAdminTokenAsync()
    {
        var loginDto = new LoginDto
        {
            Email = "admin.integration@test.com",
            Password = "TestAdmin@12345"
        };

        var response = await _client.PostAsJsonAsync(
            "/api/auth/login",
            loginDto);

        response.EnsureSuccessStatusCode();

        var result = await response.Content
            .ReadFromJsonAsync<AuthResponseDto>();

        Assert.NotNull(result);
        Assert.Contains("Admin", result.Roles);

        return result.AccessToken;
    }

    // Create an authorized request with a JWT token.
    private HttpRequestMessage CreateAuthenticatedRequest(
        HttpMethod method,
        string url,
        string token)
    {
        var request = new HttpRequestMessage(method, url);

        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        return request;
    }

    // Create a valid product DTO.
    private static CreateProductDto CreateProductDto(
        int categoryId,
        string? sku = null)
    {
        return new CreateProductDto
        {
            ProductName = "Integration Test Laptop",
            Description = "Product created during integration testing",
            SKU = sku ?? GenerateSku(),
            Price = 55000,
            StockQuantity = 10,
            CategoryId = categoryId
        };
    }

    // Create a valid update product DTO.
    private static UpdateProductDto CreateUpdateProductDto(
        int categoryId,
        string? sku = null)
    {
        return new UpdateProductDto
        {
            ProductName = "Updated Integration Laptop",
            Description = "Updated during integration testing",
            SKU = sku ?? GenerateSku(),
            Price = 65000,
            StockQuantity = 20,
            CategoryId = categoryId,
            IsActive = true
        };
    }

    // Create a product through the actual API as Admin.
    private async Task<ProductResponseDto> CreateProductThroughApiAsync(
        string adminToken,
        int categoryId)
    {
        var dto = CreateProductDto(categoryId);

        using var request = CreateAuthenticatedRequest(
            HttpMethod.Post,
            "/api/products",
            adminToken);

        request.Content = JsonContent.Create(dto);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var product = await response.Content
            .ReadFromJsonAsync<ProductResponseDto>();

        Assert.NotNull(product);

        return product;
    }

    // Test 1: Customer can retrieve all products.
    [Fact]
    public async Task GetAll_WithCustomerToken_ReturnsOk()
    {
        var token = await GetCustomerTokenAsync();

        using var request = CreateAuthenticatedRequest(
            HttpMethod.Get,
            "/api/products",
            token);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var products = await response.Content
            .ReadFromJsonAsync<List<ProductResponseDto>>();

        Assert.NotNull(products);
    }

    // Test 2: Customer can retrieve a product by ID.
    [Fact]
    public async Task GetById_WithCustomerToken_ReturnsProduct()
    {
        var adminToken = await GetAdminTokenAsync();
        var customerToken = await GetCustomerTokenAsync();

        int categoryId = await CreateCategoryAsync();

        var createdProduct = await CreateProductThroughApiAsync(
            adminToken,
            categoryId);

        using var request = CreateAuthenticatedRequest(
            HttpMethod.Get,
            $"/api/products/{createdProduct.ProductId}",
            customerToken);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var product = await response.Content
            .ReadFromJsonAsync<ProductResponseDto>();

        Assert.NotNull(product);
        Assert.Equal(createdProduct.ProductId, product.ProductId);
        Assert.Equal(createdProduct.ProductName, product.ProductName);
        Assert.Equal(createdProduct.CategoryName, product.CategoryName);
    }

    // Test 3: Missing product returns NotFound.
    [Fact]
    public async Task GetById_WithInvalidId_ReturnsNotFound()
    {
        var token = await GetCustomerTokenAsync();

        using var request = CreateAuthenticatedRequest(
            HttpMethod.Get,
            "/api/products/999999999",
            token);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // Test 4: Customer can search products.
    [Fact]
    public async Task Search_WithCustomerToken_ReturnsPagedResult()
    {
        var adminToken = await GetAdminTokenAsync();
        var customerToken = await GetCustomerTokenAsync();

        int categoryId = await CreateCategoryAsync();

        // Use the actual SKU of the created product.
        var createdProduct = await CreateProductThroughApiAsync(
            adminToken,
            categoryId);

        var searchUrl =
            $"/api/products/search?SearchTerm={createdProduct.SKU}&PageNumber=1&PageSize=10";

        using var request = CreateAuthenticatedRequest(
            HttpMethod.Get,
            searchUrl,
            customerToken);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<ProductPagedResponseDto>();

        Assert.NotNull(result);
        Assert.Equal(1, result.PageNumber);
        Assert.Equal(10, result.PageSize);
        Assert.Equal(1, result.TotalRecords);
        Assert.Contains(
            result.Products,
            product => product.ProductId == createdProduct.ProductId);
    }

    // Test 5: Admin can create a product and Inventory record.
    [Fact]
    public async Task Create_WithAdminToken_ReturnsCreatedAndCreatesInventory()
    {
        var adminToken = await GetAdminTokenAsync();

        int categoryId = await CreateCategoryAsync();

        var dto = CreateProductDto(categoryId);

        using var request = CreateAuthenticatedRequest(
            HttpMethod.Post,
            "/api/products",
            adminToken);

        request.Content = JsonContent.Create(dto);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var product = await response.Content
            .ReadFromJsonAsync<ProductResponseDto>();

        Assert.NotNull(product);

        Assert.Equal(dto.ProductName, product.ProductName);
        Assert.Equal(dto.SKU, product.SKU);
        Assert.Equal(dto.StockQuantity, product.StockQuantity);
        Assert.Equal(categoryId, product.CategoryId);

        // Verify the corresponding Inventory record in SQLite.
        using var scope = _factory.Services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var inventory = await context.Inventories
            .FirstOrDefaultAsync(
                item => item.ProductId == product.ProductId);

        Assert.NotNull(inventory);

        Assert.Equal(dto.StockQuantity, inventory.AvailableStock);
    }

    // Test 6: Customer cannot create products.
    [Fact]
    public async Task Create_WithCustomerToken_ReturnsForbidden()
    {
        var customerToken = await GetCustomerTokenAsync();

        int categoryId = await CreateCategoryAsync();

        var dto = CreateProductDto(categoryId);

        using var request = CreateAuthenticatedRequest(
            HttpMethod.Post,
            "/api/products",
            customerToken);

        request.Content = JsonContent.Create(dto);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    // Test 7: Unauthenticated user cannot create products.
    [Fact]
    public async Task Create_WithoutToken_ReturnsUnauthorized()
    {
        int categoryId = await CreateCategoryAsync();

        var dto = CreateProductDto(categoryId);

        var response = await _client.PostAsJsonAsync(
            "/api/products",
            dto);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // Test 8: Duplicate SKU returns Conflict.
    [Fact]
    public async Task Create_WithDuplicateSku_ReturnsConflict()
    {
        var adminToken = await GetAdminTokenAsync();

        int categoryId = await CreateCategoryAsync();

        var sku = GenerateSku();

        var firstDto = CreateProductDto(categoryId, sku);

        using var firstRequest = CreateAuthenticatedRequest(
            HttpMethod.Post,
            "/api/products",
            adminToken);

        firstRequest.Content = JsonContent.Create(firstDto);

        var firstResponse = await _client.SendAsync(firstRequest);

        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);

        var secondDto = CreateProductDto(categoryId, sku);

        using var secondRequest = CreateAuthenticatedRequest(
            HttpMethod.Post,
            "/api/products",
            adminToken);

        secondRequest.Content = JsonContent.Create(secondDto);

        var secondResponse = await _client.SendAsync(secondRequest);

        Assert.Equal(HttpStatusCode.Conflict, secondResponse.StatusCode);
    }

    // Test 9: Non-existing category returns Conflict.
    [Fact]
    public async Task Create_WithInvalidCategory_ReturnsConflict()
    {
        var adminToken = await GetAdminTokenAsync();

        var dto = CreateProductDto(categoryId: 999999999);

        using var request = CreateAuthenticatedRequest(
            HttpMethod.Post,
            "/api/products",
            adminToken);

        request.Content = JsonContent.Create(dto);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    // Test 10: Invalid minimum and maximum prices return BadRequest.
    [Fact]
    public async Task Search_WithInvalidPriceRange_ReturnsBadRequest()
    {
        var customerToken = await GetCustomerTokenAsync();

        using var request = CreateAuthenticatedRequest(
            HttpMethod.Get,
            "/api/products/search?MinPrice=50000&MaxPrice=10000",
            customerToken);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // Test 11: Invalid category ID in search returns BadRequest.
    [Fact]
    public async Task Search_WithInvalidCategoryId_ReturnsBadRequest()
    {
        var customerToken = await GetCustomerTokenAsync();

        using var request = CreateAuthenticatedRequest(
            HttpMethod.Get,
            "/api/products/search?CategoryId=0",
            customerToken);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // Test 12: Admin can update a product and synchronize Inventory.
    [Fact]
    public async Task Update_WithAdminToken_ReturnsOkAndUpdatesInventory()
    {
        var adminToken = await GetAdminTokenAsync();

        int categoryId = await CreateCategoryAsync();

        var createdProduct = await CreateProductThroughApiAsync(
            adminToken,
            categoryId);

        var updateDto = CreateUpdateProductDto(
            categoryId,
            GenerateSku());

        using var request = CreateAuthenticatedRequest(
            HttpMethod.Put,
            $"/api/products/{createdProduct.ProductId}",
            adminToken);

        request.Content = JsonContent.Create(updateDto);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var updatedProduct = await response.Content
            .ReadFromJsonAsync<ProductResponseDto>();

        Assert.NotNull(updatedProduct);

        Assert.Equal(
            createdProduct.ProductId,
            updatedProduct.ProductId);

        Assert.Equal(
            updateDto.ProductName,
            updatedProduct.ProductName);

        Assert.Equal(
            updateDto.SKU,
            updatedProduct.SKU);

        Assert.Equal(
            updateDto.Price,
            updatedProduct.Price);

        Assert.Equal(
            updateDto.StockQuantity,
            updatedProduct.StockQuantity);

        // Verify that Inventory stock was synchronized.
        using var scope = _factory.Services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var inventory = await context.Inventories
            .FirstOrDefaultAsync(
                item => item.ProductId == createdProduct.ProductId);

        Assert.NotNull(inventory);

        Assert.Equal(
            updateDto.StockQuantity,
            inventory.AvailableStock);
    }

    // Test 13: Updating a missing product returns NotFound.
    [Fact]
    public async Task Update_WithInvalidId_ReturnsNotFound()
    {
        var adminToken = await GetAdminTokenAsync();

        int categoryId = await CreateCategoryAsync();

        var updateDto = CreateUpdateProductDto(categoryId);

        using var request = CreateAuthenticatedRequest(
            HttpMethod.Put,
            "/api/products/999999999",
            adminToken);

        request.Content = JsonContent.Create(updateDto);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // Test 14: Updating with another product's SKU returns Conflict.
    [Fact]
    public async Task Update_WithDuplicateSku_ReturnsConflict()
    {
        var adminToken = await GetAdminTokenAsync();

        int categoryId = await CreateCategoryAsync();

        var firstProduct = await CreateProductThroughApiAsync(
            adminToken,
            categoryId);

        var secondProduct = await CreateProductThroughApiAsync(
            adminToken,
            categoryId);

        var updateDto = CreateUpdateProductDto(
            categoryId,
            secondProduct.SKU);

        using var request = CreateAuthenticatedRequest(
            HttpMethod.Put,
            $"/api/products/{firstProduct.ProductId}",
            adminToken);

        request.Content = JsonContent.Create(updateDto);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    // Test 15: Updating with a non-existing category returns Conflict.
    [Fact]
    public async Task Update_WithInvalidCategory_ReturnsConflict()
    {
        var adminToken = await GetAdminTokenAsync();

        int categoryId = await CreateCategoryAsync();

        var product = await CreateProductThroughApiAsync(
            adminToken,
            categoryId);

        var updateDto = CreateUpdateProductDto(
            categoryId: 999999999);

        using var request = CreateAuthenticatedRequest(
            HttpMethod.Put,
            $"/api/products/{product.ProductId}",
            adminToken);

        request.Content = JsonContent.Create(updateDto);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    // Test 16: Admin can delete an existing product.
    [Fact]
    public async Task Delete_WithAdminToken_ReturnsNoContent()
    {
        var adminToken = await GetAdminTokenAsync();

        int categoryId = await CreateCategoryAsync();

        var product = await CreateProductThroughApiAsync(
            adminToken,
            categoryId);

        using var request = CreateAuthenticatedRequest(
            HttpMethod.Delete,
            $"/api/products/{product.ProductId}",
            adminToken);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        // Verify that the product was deleted.
        using var scope = _factory.Services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var deletedProduct = await context.Products
            .FirstOrDefaultAsync(
                item => item.ProductId == product.ProductId);

        Assert.Null(deletedProduct);

        // Verify that the related Inventory record was cascade-deleted.
        var inventory = await context.Inventories
            .FirstOrDefaultAsync(
                item => item.ProductId == product.ProductId);

        Assert.Null(inventory);
    }

    // Test 17: Deleting a missing product returns NotFound.
    [Fact]
    public async Task Delete_WithInvalidId_ReturnsNotFound()
    {
        var adminToken = await GetAdminTokenAsync();

        using var request = CreateAuthenticatedRequest(
            HttpMethod.Delete,
            "/api/products/999999999",
            adminToken);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
