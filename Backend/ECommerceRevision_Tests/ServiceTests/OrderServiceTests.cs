
using ECommerceRevision_API.Data;
using ECommerceRevision_API.DTOs.Order;
using ECommerceRevision_API.Models;
using ECommerceRevision_API.Repositories.Interfaces;
using ECommerceRevision_API.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace ECommerceRevision_Tests.ServiceTests;

public class OrderServiceTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly ApplicationDbContext _context;
    private readonly Mock<IOrderRepository> _orderRepositoryMock;
    private readonly OrderService _orderService;

    public OrderServiceTests()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(_connection)
            .Options;

        _context = new ApplicationDbContext(options);

        _context.Database.EnsureCreated();

        _context.Database.ExecuteSqlRaw("PRAGMA foreign_keys = OFF;");

        _orderRepositoryMock = new Mock<IOrderRepository>();

        _orderService = new OrderService(
            _orderRepositoryMock.Object,
            _context);
    }

    // Test 1: Checkout successfully with valid cart items.
    [Fact]
    public async Task CheckoutAsync_ShouldCreateOrder_WhenCartContainsValidItems()
    {
        var product = CreateProduct();

        // Save product and cart item in SQLite.
        await _context.Products.AddAsync(product);
        await _context.SaveChangesAsync();

        var cart = CreateCart(product, 2);
        var cartItem = cart.CartItems.Single();

        await _context.CartItems.AddAsync(cartItem);
        await _context.SaveChangesAsync();

        _orderRepositoryMock
            .Setup(x => x.GetCartByUserIdAsync("user-1"))
            .ReturnsAsync(cart);

        _orderRepositoryMock
            .Setup(x => x.AddAsync(It.IsAny<Order>()))
            .Callback<Order>(order => _context.Orders.Add(order))
            .Returns(Task.CompletedTask);

        var result = await _orderService.CheckoutAsync(
            "user-1",
            new CheckoutRequestDto
            {
                DeliveryAddress = "123 Anna Nagar, Dindigul",
                PaymentMethod = "CashOnDelivery"
            });

        Assert.NotNull(result);
        Assert.Equal(200m, result.TotalAmount);
        Assert.Equal("Pending", result.OrderStatus);
        Assert.Equal("CashOnDelivery", result.PaymentMethod);
        Assert.Equal("Pending", result.PaymentStatus);

        Assert.Single(result.Items);
        Assert.Equal(2, result.Items[0].Quantity);
        Assert.Equal(100m, result.Items[0].UnitPrice);
        Assert.Equal(200m, result.Items[0].SubTotal);

        Assert.Equal(8, product.StockQuantity);

        Assert.Empty(await _context.CartItems.ToListAsync());

        _orderRepositoryMock.Verify(
            x => x.AddAsync(It.IsAny<Order>()),
            Times.Once);
    }

    // Test 2: Reject checkout when cart is empty.
    [Fact]
    public async Task CheckoutAsync_ShouldThrowException_WhenCartIsEmpty()
    {
        var cart = new Cart
        {
            CartId = 1,
            UserId = "user-1",
            CartItems = new List<CartItem>()
        };

        _orderRepositoryMock
            .Setup(x => x.GetCartByUserIdAsync("user-1"))
            .ReturnsAsync(cart);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _orderService.CheckoutAsync(
                "user-1",
                new CheckoutRequestDto
                {
                    DeliveryAddress = "123 Anna Nagar, Dindigul",
                    PaymentMethod = "CashOnDelivery"
                }));

        _orderRepositoryMock.Verify(
            x => x.AddAsync(It.IsAny<Order>()),
            Times.Never);
    }

    // Test 3: Reject checkout when stock is insufficient.
    [Fact]
    public async Task CheckoutAsync_ShouldThrowException_WhenStockIsInsufficient()
    {
        var product = CreateProduct(stock: 1);
        var cart = CreateCart(product, 3);

        _orderRepositoryMock
            .Setup(x => x.GetCartByUserIdAsync("user-1"))
            .ReturnsAsync(cart);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _orderService.CheckoutAsync(
                "user-1",
                new CheckoutRequestDto
                {
                    DeliveryAddress = "123 Anna Nagar, Dindigul",
                    PaymentMethod = "CashOnDelivery"
                }));

        Assert.Equal(1, product.StockQuantity);

        _orderRepositoryMock.Verify(
            x => x.AddAsync(It.IsAny<Order>()),
            Times.Never);
    }

    // Test 4: Reject unsupported payment method.
    [Fact]
    public async Task CheckoutAsync_ShouldThrowException_WhenPaymentMethodIsUnsupported()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _orderService.CheckoutAsync(
                "user-1",
                new CheckoutRequestDto
                {
                    DeliveryAddress = "123 Anna Nagar, Dindigul",
                    PaymentMethod = "Bitcoin"
                }));

        _orderRepositoryMock.Verify(
            x => x.GetCartByUserIdAsync(It.IsAny<string>()),
            Times.Never);
    }

    // Test 5: Return customer's order history.
    [Fact]
    public async Task GetMyOrdersAsync_ShouldReturnCustomerOrders()
    {
        var order = CreateOrder();

        _orderRepositoryMock
            .Setup(x => x.GetOrdersByUserIdAsync("user-1"))
            .ReturnsAsync(new List<Order> { order });

        var result = await _orderService.GetMyOrdersAsync("user-1");

        Assert.Single(result);
        Assert.Equal(1, result[0].OrderId);
        Assert.Equal("Pending", result[0].OrderStatus);
        Assert.Equal(100m, result[0].TotalAmount);
    }

    // Test 6: Return an order belonging to the customer.
    [Fact]
    public async Task GetMyOrderByIdAsync_ShouldReturnOrder_WhenUserOwnsOrder()
    {
        var order = CreateOrder();

        _orderRepositoryMock
            .Setup(x => x.GetByIdAsync(1))
            .ReturnsAsync(order);

        var result = await _orderService.GetMyOrderByIdAsync(
            "user-1",
            1);

        Assert.NotNull(result);
        Assert.Equal(1, result.OrderId);
        Assert.Equal("Pending", result.OrderStatus);
    }

    // Test 7: Reject access to another customer's order.
    [Fact]
    public async Task GetMyOrderByIdAsync_ShouldReturnNull_WhenUserDoesNotOwnOrder()
    {
        var order = CreateOrder();

        _orderRepositoryMock
            .Setup(x => x.GetByIdAsync(1))
            .ReturnsAsync(order);

        var result = await _orderService.GetMyOrderByIdAsync(
            "user-2",
            1);

        Assert.Null(result);
    }

    // Test 8: Cancel a pending order and restore stock.
    [Fact]
    public async Task CancelOrderAsync_ShouldCancelOrderAndRestoreStock()
    {
        var order = await AddTrackedOrderAsync(
            "Pending",
            "Pending");

        var result = await _orderService.CancelOrderAsync(
            "user-1",
            order.OrderId);

        Assert.NotNull(result);
        Assert.Equal("Cancelled", result.OrderStatus);
        Assert.Equal("Cancelled", result.PaymentStatus);

        // Initial stock 5 + ordered quantity 1 = 6.
        Assert.Equal(6, order.OrderItems.First().Product.StockQuantity);
    }

    // Test 9: Reject cancellation of an already cancelled order.
    [Fact]
    public async Task CancelOrderAsync_ShouldThrowException_WhenOrderIsNotPending()
    {
        var order = await AddTrackedOrderAsync(
            "Cancelled",
            "Cancelled");

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _orderService.CancelOrderAsync(
                "user-1",
                order.OrderId));
    }

    // Test 10: Return all orders for Admin.
    [Fact]
    public async Task GetAllOrdersAsync_ShouldReturnAllOrders()
    {
        var orders = new List<Order>
        {
            CreateOrder(),
            CreateOrder()
        };

        _orderRepositoryMock
            .Setup(x => x.GetAllOrdersAsync())
            .ReturnsAsync(orders);

        var result = await _orderService.GetAllOrdersAsync();

        Assert.Equal(2, result.Count);
    }

    // Test 11: Admin can move a pending order to processing.
    [Fact]
    public async Task UpdateOrderStatusAsync_ShouldUpdateStatus_WhenTransitionIsValid()
    {
        var order = CreateOrder();

        _orderRepositoryMock
            .Setup(x => x.GetByIdAsync(1))
            .ReturnsAsync(order);

        _orderRepositoryMock
            .Setup(x => x.SaveChangesAsync())
            .ReturnsAsync(true);

        var result = await _orderService.UpdateOrderStatusAsync(
            1,
            new UpdateOrderStatusDto
            {
                OrderStatus = "Processing"
            });

        Assert.NotNull(result);
        Assert.Equal("Processing", result.OrderStatus);

        _orderRepositoryMock.Verify(
            x => x.SaveChangesAsync(),
            Times.Once);
    }

    // Test 12: Reject an invalid order status transition.
    [Fact]
    public async Task UpdateOrderStatusAsync_ShouldThrowException_WhenTransitionIsInvalid()
    {
        var order = CreateOrder();
        order.OrderStatus = "Cancelled";

        _orderRepositoryMock
            .Setup(x => x.GetByIdAsync(1))
            .ReturnsAsync(order);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _orderService.UpdateOrderStatusAsync(
                1,
                new UpdateOrderStatusDto
                {
                    OrderStatus = "Processing"
                }));

        _orderRepositoryMock.Verify(
            x => x.SaveChangesAsync(),
            Times.Never);
    }

    // Test 13: Return null when the requested order does not exist.
    [Fact]
    public async Task UpdateOrderStatusAsync_ShouldReturnNull_WhenOrderDoesNotExist()
    {
        _orderRepositoryMock
            .Setup(x => x.GetByIdAsync(99))
            .ReturnsAsync((Order?)null);

        var result = await _orderService.UpdateOrderStatusAsync(
            99,
            new UpdateOrderStatusDto
            {
                OrderStatus = "Processing"
            });

        Assert.Null(result);
    }

    // Helper: Create a product for testing.
    private static Product CreateProduct(int stock = 10)
    {
        return new Product
        {
            ProductId = 2,
            ProductName = "Dell Laptop",
            SKU = "LAP001",
            Price = 100m,
            StockQuantity = stock,
            IsActive = true
        };
    }

    // Helper: Create a cart containing one product.
    private static Cart CreateCart(Product product, int quantity)
    {
        return new Cart
        {
            CartId = 1,
            UserId = "user-1",
            CartItems = new List<CartItem>
            {
                new CartItem
                {
                    CartItemId = 1,
                    CartId = 1,
                    ProductId = product.ProductId,
                    Quantity = quantity,
                    Product = product
                }
            }
        };
    }

    // Helper: Create an order for testing.
    private static Order CreateOrder()
    {
        var product = CreateProduct();

        var order = new Order
        {
            OrderId = 1,
            UserId = "user-1",
            OrderDate = DateTime.UtcNow,
            TotalAmount = 100m,
            OrderStatus = "Pending",
            DeliveryAddress = "123 Anna Nagar, Dindigul",
            OrderItems = new List<OrderItem>(),
            Payment = new Payment
            {
                PaymentMethod = "CashOnDelivery",
                Amount = 100m,
                PaymentStatus = "Pending"
            }
        };

        order.OrderItems.Add(new OrderItem
        {
            OrderItemId = 1,
            OrderId = 1,
            ProductId = product.ProductId,
            Quantity = 1,
            UnitPrice = 100m,
            Product = product,
            Order = order
        });

        return order;
    }

    // Helper: Add a tracked order to SQLite.
    private async Task<Order> AddTrackedOrderAsync(
        string orderStatus,
        string paymentStatus)
    {
        var product = CreateProduct(stock: 5);
        var order = CreateOrder();

        order.OrderStatus = orderStatus;
        order.Payment!.PaymentStatus = paymentStatus;
        order.OrderItems.First().Product = product;
        order.OrderItems.First().Order = order;

        await _context.Orders.AddAsync(order);
        await _context.SaveChangesAsync();

        _orderRepositoryMock
            .Setup(x => x.GetByIdAsync(order.OrderId))
            .ReturnsAsync(order);

        return order;
    }

    // Dispose database resources after each test.
    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }
}
