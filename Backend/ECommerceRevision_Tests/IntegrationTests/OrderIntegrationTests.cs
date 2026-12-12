
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

using ECommerceRevision_API.Data;
using ECommerceRevision_API.DTOs.Auth;
using ECommerceRevision_API.DTOs.Cart;
using ECommerceRevision_API.DTOs.Order;
using ECommerceRevision_API.Models;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ECommerceRevision_Tests.IntegrationTests;

public class OrderIntegrationTests
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public OrderIntegrationTests(
        CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    private static string GenerateEmail()
    {
        return $"order_test_{Guid.NewGuid():N}@test.com";
    }

    private static string GenerateSku()
    {
        return $"ORDER-{Guid.NewGuid():N}"[..20];
    }

    // Register a customer and return the JWT.
    private async Task<string> GetCustomerTokenAsync()
    {
        var dto = new RegisterDto
        {
            FullName = "Order Integration Customer",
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

    // Login with the seeded integration-test Admin.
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
        decimal price = 1000)
    {
        using var scope = _factory.Services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var category = new Category
        {
            CategoryName = $"Order-{Guid.NewGuid():N}"[..20],
            Description = "Order integration test category"
        };

        var product = new Product
        {
            ProductName = "Order Integration Product",
            Description = "Product for order integration tests",
            SKU = GenerateSku(),
            Price = price,
            StockQuantity = stockQuantity,
            Category = category,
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

    // Add a product to the customer's cart.
    private async Task AddProductToCartAsync(
        string token,
        int productId,
        int quantity)
    {
        var dto = new AddToCartDto
        {
            ProductId = productId,
            Quantity = quantity
        };

        using var request = CreateRequest(
            HttpMethod.Post,
            "/api/cart/items",
            token);

        request.Content = JsonContent.Create(dto);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    // Create a checkout request.
    private static CheckoutRequestDto CreateCheckoutDto(
        string paymentMethod = "CashOnDelivery")
    {
        return new CheckoutRequestDto
        {
            DeliveryAddress =
                "123 Integration Test Street, Chennai, Tamil Nadu",
            PaymentMethod = paymentMethod
        };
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

    // Checkout and return the created order.
    private async Task<OrderResponseDto> CheckoutAsync(
        string token,
        string paymentMethod = "CashOnDelivery")
    {
        var dto = CreateCheckoutDto(paymentMethod);

        using var request = CreateRequest(
            HttpMethod.Post,
            "/api/orders/checkout",
            token);

        request.Content = JsonContent.Create(dto);

        var response = await _client.SendAsync(request);

        Assert.Equal(
            HttpStatusCode.Created,
            response.StatusCode);

        var order = await response.Content
            .ReadFromJsonAsync<OrderResponseDto>();

        Assert.NotNull(order);

        return order;
    }

    // Test 1: Empty cart cannot be checked out.
    [Fact]
    public async Task Checkout_WithEmptyCart_ReturnsBadRequest()
    {
        var token = await GetCustomerTokenAsync();

        var dto = CreateCheckoutDto();

        using var request = CreateRequest(
            HttpMethod.Post,
            "/api/orders/checkout",
            token);

        request.Content = JsonContent.Create(dto);

        var response = await _client.SendAsync(request);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    // Test 2: Successful COD checkout creates an order.
    [Fact]
    public async Task Checkout_WithCashOnDelivery_CreatesPendingOrder()
    {
        var token = await GetCustomerTokenAsync();
        int productId = await CreateProductAsync();

        await AddProductToCartAsync(token, productId, 2);

        var order = await CheckoutAsync(token);

        Assert.True(order.OrderId > 0);
        Assert.Equal(2000, order.TotalAmount);
        Assert.Equal("Pending", order.OrderStatus);
        Assert.Equal("CashOnDelivery", order.PaymentMethod);
        Assert.Equal("Pending", order.PaymentStatus);
        Assert.Single(order.Items);
        Assert.Equal(2, order.Items[0].Quantity);
    }

    // Test 3: UPI checkout creates a successful payment.
    [Fact]
    public async Task Checkout_WithUpi_CreatesSuccessfulPayment()
    {
        var token = await GetCustomerTokenAsync();
        int productId = await CreateProductAsync();

        await AddProductToCartAsync(token, productId, 1);

        var order = await CheckoutAsync(token, "UPI");

        Assert.Equal("UPI", order.PaymentMethod);
        Assert.Equal("Successful", order.PaymentStatus);
        Assert.Equal("Pending", order.OrderStatus);
    }

    // Test 4: Checkout reduces Product and Inventory stock
    // and removes purchased cart items.
    [Fact]
    public async Task Checkout_ReducesStockAndClearsCart()
    {
        var token = await GetCustomerTokenAsync();
        int productId = await CreateProductAsync(stockQuantity: 10);

        await AddProductToCartAsync(token, productId, 3);

        var order = await CheckoutAsync(token);

        using var scope = _factory.Services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var product = await context.Products
            .Include(item => item.Inventory)
            .FirstAsync(item => item.ProductId == productId);

        Assert.Equal(7, product.StockQuantity);
        Assert.NotNull(product.Inventory);
        Assert.Equal(7, product.Inventory.AvailableStock);

        var cartItemExists = await context.CartItems
            .AnyAsync(item => item.ProductId == productId);

        Assert.False(cartItemExists);

        Assert.True(order.OrderId > 0);
    }

    // Test 5: Insufficient stock prevents checkout.
    [Fact]
    public async Task Checkout_WithInsufficientStock_ReturnsBadRequest()
    {
        var token = await GetCustomerTokenAsync();
        int productId = await CreateProductAsync(stockQuantity: 2);

        await AddProductToCartAsync(token, productId, 2);

        int ordersBeforeCheckout;

        // Reduce stock after adding the product to the cart.
        using (var scope = _factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            var product = await context.Products
                .Include(item => item.Inventory)
                .FirstAsync(item => item.ProductId == productId);

            product.StockQuantity = 1;
            product.Inventory.AvailableStock = 1;

            ordersBeforeCheckout = await context.Orders.CountAsync();

            await context.SaveChangesAsync();
        }

        var dto = CreateCheckoutDto();

        using var request = CreateRequest(
            HttpMethod.Post,
            "/api/orders/checkout",
            token);

        request.Content = JsonContent.Create(dto);

        var response = await _client.SendAsync(request);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);

        // Verify that the failed checkout did not create an order.
        using var verificationScope =
            _factory.Services.CreateScope();

        var verificationContext = verificationScope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        int ordersAfterCheckout =
            await verificationContext.Orders.CountAsync();

        Assert.Equal(ordersBeforeCheckout, ordersAfterCheckout);

        // The cart item must remain available.
        Assert.True(await verificationContext.CartItems
            .AnyAsync(item => item.ProductId == productId));

        // Product and Inventory stock must remain unchanged.
        var verifiedProduct = await verificationContext.Products
            .Include(item => item.Inventory)
            .FirstAsync(item => item.ProductId == productId);

        Assert.Equal(1, verifiedProduct.StockQuantity);
        Assert.Equal(1, verifiedProduct.Inventory.AvailableStock);
    }

    // Test 6: Customer can retrieve their order history.
    [Fact]
    public async Task GetMyOrders_WithCustomerToken_ReturnsOrders()
    {
        var token = await GetCustomerTokenAsync();
        int productId = await CreateProductAsync();

        await AddProductToCartAsync(token, productId, 1);

        var createdOrder = await CheckoutAsync(token);

        using var request = CreateRequest(
            HttpMethod.Get,
            "/api/orders/my-orders",
            token);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var orders = await response.Content
            .ReadFromJsonAsync<List<OrderResponseDto>>();

        Assert.NotNull(orders);

        Assert.Contains(
            orders,
            order => order.OrderId == createdOrder.OrderId);
    }

    // Test 7: Customer can retrieve their own order.
    [Fact]
    public async Task GetMyOrderById_WithOwnOrder_ReturnsOrder()
    {
        var token = await GetCustomerTokenAsync();
        int productId = await CreateProductAsync();

        await AddProductToCartAsync(token, productId, 1);

        var createdOrder = await CheckoutAsync(token);

        using var request = CreateRequest(
            HttpMethod.Get,
            $"/api/orders/my-orders/{createdOrder.OrderId}",
            token);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var order = await response.Content
            .ReadFromJsonAsync<OrderResponseDto>();

        Assert.NotNull(order);
        Assert.Equal(createdOrder.OrderId, order.OrderId);
    }

    // Test 8: Customer cannot retrieve another customer's order.
    [Fact]
    public async Task GetMyOrderById_WithAnotherCustomersOrder_ReturnsNotFound()
    {
        var firstCustomerToken = await GetCustomerTokenAsync();
        var secondCustomerToken = await GetCustomerTokenAsync();

        int productId = await CreateProductAsync();

        await AddProductToCartAsync(
            firstCustomerToken,
            productId,
            1);

        var order = await CheckoutAsync(firstCustomerToken);

        using var request = CreateRequest(
            HttpMethod.Get,
            $"/api/orders/my-orders/{order.OrderId}",
            secondCustomerToken);

        var response = await _client.SendAsync(request);

        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    // Test 9: Customer can cancel a pending order.
    [Fact]
    public async Task CancelOrder_WithPendingOrder_RestoresStock()
    {
        var token = await GetCustomerTokenAsync();
        int productId = await CreateProductAsync(stockQuantity: 10);

        await AddProductToCartAsync(token, productId, 3);

        var order = await CheckoutAsync(token);

        using var request = CreateRequest(
            HttpMethod.Put,
            $"/api/orders/{order.OrderId}/cancel",
            token);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var cancelledOrder = await response.Content
            .ReadFromJsonAsync<OrderResponseDto>();

        Assert.NotNull(cancelledOrder);
        Assert.Equal("Cancelled", cancelledOrder.OrderStatus);
        Assert.Equal("Cancelled", cancelledOrder.PaymentStatus);

        using var scope = _factory.Services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var product = await context.Products
            .Include(item => item.Inventory)
            .FirstAsync(item => item.ProductId == productId);

        Assert.Equal(10, product.StockQuantity);
        Assert.Equal(10, product.Inventory.AvailableStock);
    }

    // Test 10: Cancelling a successful online payment marks it refunded.
    [Fact]
    public async Task CancelOrder_WithSuccessfulPayment_MarksPaymentRefunded()
    {
        var token = await GetCustomerTokenAsync();
        int productId = await CreateProductAsync();

        await AddProductToCartAsync(token, productId, 1);

        var order = await CheckoutAsync(token, "UPI");

        using var request = CreateRequest(
            HttpMethod.Put,
            $"/api/orders/{order.OrderId}/cancel",
            token);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var cancelledOrder = await response.Content
            .ReadFromJsonAsync<OrderResponseDto>();

        Assert.NotNull(cancelledOrder);
        Assert.Equal("Cancelled", cancelledOrder.OrderStatus);
        Assert.Equal("Refunded", cancelledOrder.PaymentStatus);
    }

    // Test 11: Customer cannot cancel another customer's order.
    [Fact]
    public async Task CancelOrder_WithAnotherCustomersOrder_ReturnsNotFound()
    {
        var firstCustomerToken = await GetCustomerTokenAsync();
        var secondCustomerToken = await GetCustomerTokenAsync();

        int productId = await CreateProductAsync();

        await AddProductToCartAsync(
            firstCustomerToken,
            productId,
            1);

        var order = await CheckoutAsync(firstCustomerToken);

        using var request = CreateRequest(
            HttpMethod.Put,
            $"/api/orders/{order.OrderId}/cancel",
            secondCustomerToken);

        var response = await _client.SendAsync(request);

        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    // Test 12: Unauthenticated user cannot retrieve orders.
    [Fact]
    public async Task GetMyOrders_WithoutToken_ReturnsUnauthorized()
    {
        var response = await _client.GetAsync(
            "/api/orders/my-orders");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    // Test 13: Admin can retrieve all orders.
    [Fact]
    public async Task GetAllOrders_WithAdminToken_ReturnsOk()
    {
        var adminToken = await GetAdminTokenAsync();

        using var request = CreateRequest(
            HttpMethod.Get,
            "/api/orders",
            adminToken);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var orders = await response.Content
            .ReadFromJsonAsync<List<OrderResponseDto>>();

        Assert.NotNull(orders);
    }

    // Test 14: Customer cannot retrieve all orders.
    [Fact]
    public async Task GetAllOrders_WithCustomerToken_ReturnsForbidden()
    {
        var customerToken = await GetCustomerTokenAsync();

        using var request = CreateRequest(
            HttpMethod.Get,
            "/api/orders",
            customerToken);

        var response = await _client.SendAsync(request);

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    // Test 15: Admin can update an order from Pending to Processing.
    [Fact]
    public async Task UpdateOrderStatus_WithAdminToken_ReturnsProcessing()
    {
        var customerToken = await GetCustomerTokenAsync();
        var adminToken = await GetAdminTokenAsync();

        int productId = await CreateProductAsync();

        await AddProductToCartAsync(customerToken, productId, 1);

        var order = await CheckoutAsync(customerToken);

        var dto = new UpdateOrderStatusDto
        {
            OrderStatus = "Processing"
        };

        using var request = CreateRequest(
            HttpMethod.Put,
            $"/api/orders/{order.OrderId}/status",
            adminToken);

        request.Content = JsonContent.Create(dto);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var updatedOrder = await response.Content
            .ReadFromJsonAsync<OrderResponseDto>();

        Assert.NotNull(updatedOrder);
        Assert.Equal("Processing", updatedOrder.OrderStatus);
    }

    // Test 16: Invalid order status transition is rejected.
    [Fact]
    public async Task UpdateOrderStatus_WithInvalidTransition_ReturnsBadRequest()
    {
        var customerToken = await GetCustomerTokenAsync();
        var adminToken = await GetAdminTokenAsync();

        int productId = await CreateProductAsync();

        await AddProductToCartAsync(customerToken, productId, 1);

        var order = await CheckoutAsync(customerToken);

        var dto = new UpdateOrderStatusDto
        {
            OrderStatus = "Delivered"
        };

        using var request = CreateRequest(
            HttpMethod.Put,
            $"/api/orders/{order.OrderId}/status",
            adminToken);

        request.Content = JsonContent.Create(dto);

        var response = await _client.SendAsync(request);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }
}
