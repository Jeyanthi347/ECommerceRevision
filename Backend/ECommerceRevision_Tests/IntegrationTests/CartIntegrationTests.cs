
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

using ECommerceRevision_API.Data;
using ECommerceRevision_API.DTOs.Auth;
using ECommerceRevision_API.DTOs.Cart;
using ECommerceRevision_API.DTOs.Product;
using ECommerceRevision_API.Models;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ECommerceRevision_Tests.IntegrationTests;

public class CartIntegrationTests
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public CartIntegrationTests(
        CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    private static string GenerateEmail()
    {
        return $"cart_test_{Guid.NewGuid():N}@test.com";
    }

    private static string GenerateSku()
    {
        return $"CART-{Guid.NewGuid():N}"[..20];
    }

    // Register a customer and obtain a JWT.
    private async Task<string> GetCustomerTokenAsync()
    {
        var dto = new RegisterDto
        {
            FullName = "Cart Integration Customer",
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

    // Create a category for product creation.
    private async Task<int> CreateCategoryAsync()
    {
        using var scope = _factory.Services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var category = new Category
        {
            CategoryName = $"Cart-{Guid.NewGuid():N}"[..20],
            Description = "Cart integration category"
        };

        context.Categories.Add(category);

        await context.SaveChangesAsync();

        return category.CategoryId;
    }

    // Create a product directly in the test database.
    private async Task<int> CreateProductAsync(
        int stockQuantity = 10,
        decimal price = 1000)
    {
        using var scope = _factory.Services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        int categoryId = await CreateCategoryUsingContextAsync(context);

        var product = new Product
        {
            ProductName = "Cart Integration Product",
            Description = "Product for cart API tests",
            SKU = GenerateSku(),
            Price = price,
            StockQuantity = stockQuantity,
            CategoryId = categoryId,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            Inventory = new Inventory
            {
                AvailableStock = stockQuantity,
                ReorderLevel = 5,
                LastUpdated = DateTime.UtcNow
            }
        };

        context.Products.Add(product);

        await context.SaveChangesAsync();

        return product.ProductId;
    }

    private static async Task<int> CreateCategoryUsingContextAsync(
        ApplicationDbContext context)
    {
        var category = new Category
        {
            CategoryName = $"Cart-{Guid.NewGuid():N}"[..20],
            Description = "Cart integration category"
        };

        context.Categories.Add(category);

        await context.SaveChangesAsync();

        return category.CategoryId;
    }

    // Create an authenticated request.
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

    // Test 1: Customer can retrieve an empty cart.
    [Fact]
    public async Task GetCart_WithCustomerToken_ReturnsOk()
    {
        var token = await GetCustomerTokenAsync();

        using var request = CreateRequest(
            HttpMethod.Get,
            "/api/cart",
            token);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var cart = await response.Content
            .ReadFromJsonAsync<CartResponseDto>();

        Assert.NotNull(cart);
        Assert.Empty(cart.Items);
        Assert.Equal(0, cart.TotalItems);
        Assert.Equal(0, cart.TotalAmount);
    }

    // Test 2: Customer can add a product to the cart.
    [Fact]
    public async Task AddToCart_WithValidProduct_ReturnsOk()
    {
        var token = await GetCustomerTokenAsync();
        int productId = await CreateProductAsync();

        var dto = new AddToCartDto
        {
            ProductId = productId,
            Quantity = 2
        };

        using var request = CreateRequest(
            HttpMethod.Post,
            "/api/cart/items",
            token);

        request.Content = JsonContent.Create(dto);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var cart = await response.Content
            .ReadFromJsonAsync<CartResponseDto>();

        Assert.NotNull(cart);
        Assert.Single(cart.Items);
        Assert.Equal(2, cart.TotalItems);
        Assert.Equal(2000, cart.TotalAmount);
        Assert.Equal(productId, cart.Items[0].ProductId);
    }

    // Test 3: Adding the same product increases quantity.
    [Fact]
    public async Task AddToCart_WithExistingProduct_IncreasesQuantity()
    {
        var token = await GetCustomerTokenAsync();
        int productId = await CreateProductAsync();

        var firstDto = new AddToCartDto
        {
            ProductId = productId,
            Quantity = 2
        };

        var secondDto = new AddToCartDto
        {
            ProductId = productId,
            Quantity = 3
        };

        using var firstRequest = CreateRequest(
            HttpMethod.Post,
            "/api/cart/items",
            token);

        firstRequest.Content = JsonContent.Create(firstDto);

        var firstResponse = await _client.SendAsync(firstRequest);

        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);

        using var secondRequest = CreateRequest(
            HttpMethod.Post,
            "/api/cart/items",
            token);

        secondRequest.Content = JsonContent.Create(secondDto);

        var secondResponse = await _client.SendAsync(secondRequest);

        Assert.Equal(HttpStatusCode.OK, secondResponse.StatusCode);

        var cart = await secondResponse.Content
            .ReadFromJsonAsync<CartResponseDto>();

        Assert.NotNull(cart);
        Assert.Single(cart.Items);
        Assert.Equal(5, cart.Items[0].Quantity);
        Assert.Equal(5, cart.TotalItems);
    }

    // Test 4: Adding more than available stock is rejected.
    [Fact]
    public async Task AddToCart_WithInsufficientStock_ReturnsBadRequest()
    {
        var token = await GetCustomerTokenAsync();
        int productId = await CreateProductAsync(stockQuantity: 2);

        var dto = new AddToCartDto
        {
            ProductId = productId,
            Quantity = 5
        };

        using var request = CreateRequest(
            HttpMethod.Post,
            "/api/cart/items",
            token);

        request.Content = JsonContent.Create(dto);

        var response = await _client.SendAsync(request);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    // Test 5: Adding a missing product is rejected.
    [Fact]
    public async Task AddToCart_WithMissingProduct_ReturnsBadRequest()
    {
        var token = await GetCustomerTokenAsync();

        var dto = new AddToCartDto
        {
            ProductId = 999999999,
            Quantity = 1
        };

        using var request = CreateRequest(
            HttpMethod.Post,
            "/api/cart/items",
            token);

        request.Content = JsonContent.Create(dto);

        var response = await _client.SendAsync(request);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    // Test 6: Customer can update cart item quantity.
    [Fact]
    public async Task UpdateCartItem_WithValidQuantity_ReturnsOk()
    {
        var token = await GetCustomerTokenAsync();
        int productId = await CreateProductAsync();

        var addDto = new AddToCartDto
        {
            ProductId = productId,
            Quantity = 2
        };

        using var addRequest = CreateRequest(
            HttpMethod.Post,
            "/api/cart/items",
            token);

        addRequest.Content = JsonContent.Create(addDto);

        var addResponse = await _client.SendAsync(addRequest);

        Assert.Equal(HttpStatusCode.OK, addResponse.StatusCode);

        var updateDto = new UpdateCartItemDto
        {
            Quantity = 4
        };

        using var updateRequest = CreateRequest(
            HttpMethod.Put,
            $"/api/cart/items/{productId}",
            token);

        updateRequest.Content = JsonContent.Create(updateDto);

        var updateResponse = await _client.SendAsync(updateRequest);

        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);

        var cart = await updateResponse.Content
            .ReadFromJsonAsync<CartResponseDto>();

        Assert.NotNull(cart);
        Assert.Equal(4, cart.Items.Single().Quantity);
        Assert.Equal(4, cart.TotalItems);
        Assert.Equal(4000, cart.TotalAmount);
    }

    // Test 7: Updating a missing cart item returns NotFound.
    [Fact]
    public async Task UpdateCartItem_WithMissingProduct_ReturnsNotFound()
    {
        var token = await GetCustomerTokenAsync();

        var dto = new UpdateCartItemDto
        {
            Quantity = 2
        };

        using var request = CreateRequest(
            HttpMethod.Put,
            "/api/cart/items/999999999",
            token);

        request.Content = JsonContent.Create(dto);

        var response = await _client.SendAsync(request);

        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    // Test 8: Customer can remove an item from the cart.
    [Fact]
    public async Task RemoveCartItem_WithExistingProduct_ReturnsOk()
    {
        var token = await GetCustomerTokenAsync();
        int productId = await CreateProductAsync();

        var addDto = new AddToCartDto
        {
            ProductId = productId,
            Quantity = 2
        };

        using var addRequest = CreateRequest(
            HttpMethod.Post,
            "/api/cart/items",
            token);

        addRequest.Content = JsonContent.Create(addDto);

        var addResponse = await _client.SendAsync(addRequest);

        Assert.Equal(HttpStatusCode.OK, addResponse.StatusCode);

        using var removeRequest = CreateRequest(
            HttpMethod.Delete,
            $"/api/cart/items/{productId}",
            token);

        var removeResponse = await _client.SendAsync(removeRequest);

        Assert.Equal(HttpStatusCode.OK, removeResponse.StatusCode);

        var cart = await removeResponse.Content
            .ReadFromJsonAsync<CartResponseDto>();

        Assert.NotNull(cart);
        Assert.Empty(cart.Items);
        Assert.Equal(0, cart.TotalItems);
    }

    // Test 9: Unauthenticated users cannot access the cart.
    [Fact]
    public async Task GetCart_WithoutToken_ReturnsUnauthorized()
    {
        var response = await _client.GetAsync("/api/cart");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    // Test 10: Admin cannot access the customer cart.
    [Fact]
    public async Task GetCart_WithAdminToken_ReturnsForbidden()
    {
        var loginDto = new LoginDto
        {
            Email = "admin.integration@test.com",
            Password = "TestAdmin@12345"
        };

        var loginResponse = await _client.PostAsJsonAsync(
            "/api/auth/login",
            loginDto);

        loginResponse.EnsureSuccessStatusCode();

        var admin = await loginResponse.Content
            .ReadFromJsonAsync<AuthResponseDto>();

        Assert.NotNull(admin);

        using var request = CreateRequest(
            HttpMethod.Get,
            "/api/cart",
            admin.AccessToken);

        var response = await _client.SendAsync(request);

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }
}
