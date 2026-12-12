
using ECommerceRevision_API.DTOs.Cart;
using ECommerceRevision_API.Models;
using ECommerceRevision_API.Repositories.Interfaces;
using ECommerceRevision_API.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace ECommerceRevision_Tests.ServiceTests;

public class CartServiceTests
{
    private readonly Mock<ICartRepository> _cartRepositoryMock;
    private readonly Mock<IProductRepository> _productRepositoryMock;
    private readonly CartService _cartService;

    public CartServiceTests()
    {
        _cartRepositoryMock = new Mock<ICartRepository>();
        _productRepositoryMock = new Mock<IProductRepository>();

        // Provide a null logger for unit testing.
        _cartService = new CartService(
            _cartRepositoryMock.Object,
            _productRepositoryMock.Object,
            NullLogger<CartService>.Instance);
    }

    // Test 1: Return empty cart when customer has no cart
    [Fact]
    public async Task GetCartAsync_ShouldReturnEmptyCart_WhenCartDoesNotExist()
    {
        _cartRepositoryMock
            .Setup(x => x.GetByUserIdAsync("user-1"))
            .ReturnsAsync((Cart?)null);

        var result = await _cartService.GetCartAsync("user-1");

        Assert.NotNull(result);
        Assert.Equal(0, result.CartId);
        Assert.Empty(result.Items);
        Assert.Equal(0, result.TotalItems);
        Assert.Equal(0, result.TotalAmount);
    }

    // Test 2: Return cart with calculated totals
    [Fact]
    public async Task GetCartAsync_ShouldReturnCartWithCorrectTotals()
    {
        var product = new Product
        {
            ProductId = 2,
            ProductName = "Dell Laptop",
            SKU = "LAP001",
            Price = 55000,
            StockQuantity = 10,
            IsActive = true
        };

        var cart = new Cart
        {
            CartId = 1,
            UserId = "user-1",
            CartItems = new List<CartItem>
            {
                new CartItem
                {
                    CartItemId = 1,
                    CartId = 1,
                    ProductId = 2,
                    Quantity = 2,
                    Product = product
                }
            }
        };

        _cartRepositoryMock
            .Setup(x => x.GetByUserIdAsync("user-1"))
            .ReturnsAsync(cart);

        var result = await _cartService.GetCartAsync("user-1");

        Assert.Equal(1, result.CartId);
        Assert.Single(result.Items);
        Assert.Equal(2, result.TotalItems);
        Assert.Equal(110000, result.TotalAmount);
        Assert.Equal("Dell Laptop", result.Items[0].ProductName);
        Assert.Equal(110000, result.Items[0].SubTotal);
    }

    // Test 3: Add a new product to a new cart
    [Fact]
    public async Task AddToCartAsync_ShouldCreateCartAndAddProduct()
    {
        var product = new Product
        {
            ProductId = 2,
            ProductName = "Dell Laptop",
            SKU = "LAP001",
            Price = 55000,
            StockQuantity = 10,
            IsActive = true
        };

        var cart = new Cart
        {
            CartId = 1,
            UserId = "user-1"
        };

        _productRepositoryMock
            .Setup(x => x.GetByIdAsync(2))
            .ReturnsAsync(product);

        _cartRepositoryMock
            .SetupSequence(x => x.GetByUserIdAsync("user-1"))
            .ReturnsAsync((Cart?)null)
            .ReturnsAsync(cart);

        _cartRepositoryMock
            .Setup(x => x.AddCartAsync(It.IsAny<Cart>()))
            .Returns(Task.CompletedTask);

        _cartRepositoryMock
            .Setup(x => x.GetCartItemAsync(1, 2))
            .ReturnsAsync((CartItem?)null);

        _cartRepositoryMock
            .Setup(x => x.AddCartItemAsync(It.IsAny<CartItem>()))
            .Callback<CartItem>(item =>
            {
                item.Product = product;
                cart.CartItems.Add(item);
            })
            .Returns(Task.CompletedTask);

        _cartRepositoryMock
            .Setup(x => x.SaveChangesAsync())
            .ReturnsAsync(true);

        var result = await _cartService.AddToCartAsync(
            "user-1",
            new AddToCartDto
            {
                ProductId = 2,
                Quantity = 2
            });

        Assert.Equal(1, result.CartId);
        Assert.Single(result.Items);
        Assert.Equal(2, result.TotalItems);
        Assert.Equal(110000, result.TotalAmount);

        _cartRepositoryMock.Verify(
            x => x.AddCartAsync(It.IsAny<Cart>()),
            Times.Once);

        _cartRepositoryMock.Verify(
            x => x.AddCartItemAsync(It.IsAny<CartItem>()),
            Times.Once);
    }

    // Test 4: Increase quantity when product already exists
    [Fact]
    public async Task AddToCartAsync_ShouldIncreaseQuantity_WhenProductAlreadyExists()
    {
        var product = new Product
        {
            ProductId = 2,
            ProductName = "Dell Laptop",
            SKU = "LAP001",
            Price = 55000,
            StockQuantity = 10,
            IsActive = true
        };

        var existingItem = new CartItem
        {
            CartItemId = 1,
            CartId = 1,
            ProductId = 2,
            Quantity = 2,
            Product = product
        };

        var cart = new Cart
        {
            CartId = 1,
            UserId = "user-1",
            CartItems = new List<CartItem> { existingItem }
        };

        _productRepositoryMock
            .Setup(x => x.GetByIdAsync(2))
            .ReturnsAsync(product);

        _cartRepositoryMock
            .Setup(x => x.GetByUserIdAsync("user-1"))
            .ReturnsAsync(cart);

        _cartRepositoryMock
            .Setup(x => x.GetCartItemAsync(1, 2))
            .ReturnsAsync(existingItem);

        _cartRepositoryMock
            .Setup(x => x.UpdateCartItemAsync(existingItem))
            .Returns(Task.CompletedTask);

        _cartRepositoryMock
            .Setup(x => x.SaveChangesAsync())
            .ReturnsAsync(true);

        var result = await _cartService.AddToCartAsync(
            "user-1",
            new AddToCartDto
            {
                ProductId = 2,
                Quantity = 1
            });

        Assert.Equal(3, result.Items[0].Quantity);
        Assert.Equal(165000, result.TotalAmount);

        _cartRepositoryMock.Verify(
            x => x.UpdateCartItemAsync(existingItem),
            Times.Once);

        _cartRepositoryMock.Verify(
            x => x.AddCartItemAsync(It.IsAny<CartItem>()),
            Times.Never);
    }

    // Test 5: Reject inactive or missing product
    [Fact]
    public async Task AddToCartAsync_ShouldThrowException_WhenProductDoesNotExist()
    {
        _productRepositoryMock
            .Setup(x => x.GetByIdAsync(99))
            .ReturnsAsync((Product?)null);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _cartService.AddToCartAsync(
                "user-1",
                new AddToCartDto
                {
                    ProductId = 99,
                    Quantity = 1
                }));
    }

    // Test 6: Reject quantity greater than available stock
    [Fact]
    public async Task AddToCartAsync_ShouldThrowException_WhenStockIsInsufficient()
    {
        var product = new Product
        {
            ProductId = 2,
            ProductName = "Dell Laptop",
            SKU = "LAP001",
            Price = 55000,
            StockQuantity = 2,
            IsActive = true
        };

        _productRepositoryMock
            .Setup(x => x.GetByIdAsync(2))
            .ReturnsAsync(product);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _cartService.AddToCartAsync(
                "user-1",
                new AddToCartDto
                {
                    ProductId = 2,
                    Quantity = 5
                }));
    }

    // Test 7: Update existing cart item quantity
    [Fact]
    public async Task UpdateCartItemAsync_ShouldUpdateQuantity()
    {
        var product = new Product
        {
            ProductId = 2,
            ProductName = "Dell Laptop",
            SKU = "LAP001",
            Price = 55000,
            StockQuantity = 10,
            IsActive = true
        };

        var cartItem = new CartItem
        {
            CartItemId = 1,
            CartId = 1,
            ProductId = 2,
            Quantity = 2,
            Product = product
        };

        var cart = new Cart
        {
            CartId = 1,
            UserId = "user-1",
            CartItems = new List<CartItem> { cartItem }
        };

        _cartRepositoryMock
            .Setup(x => x.GetByUserIdAsync("user-1"))
            .ReturnsAsync(cart);

        _cartRepositoryMock
            .Setup(x => x.GetCartItemAsync(1, 2))
            .ReturnsAsync(cartItem);

        _cartRepositoryMock
            .Setup(x => x.UpdateCartItemAsync(cartItem))
            .Returns(Task.CompletedTask);

        _cartRepositoryMock
            .Setup(x => x.SaveChangesAsync())
            .ReturnsAsync(true);

        var result = await _cartService.UpdateCartItemAsync(
            "user-1",
            2,
            new UpdateCartItemDto
            {
                Quantity = 5
            });

        Assert.NotNull(result);
        Assert.Equal(5, result.Items[0].Quantity);
        Assert.Equal(275000, result.TotalAmount);
    }

    // Test 8: Reject update when requested quantity exceeds stock
    [Fact]
    public async Task UpdateCartItemAsync_ShouldThrowException_WhenQuantityExceedsStock()
    {
        var product = new Product
        {
            ProductId = 2,
            ProductName = "Dell Laptop",
            SKU = "LAP001",
            Price = 55000,
            StockQuantity = 3,
            IsActive = true
        };

        var cartItem = new CartItem
        {
            CartItemId = 1,
            CartId = 1,
            ProductId = 2,
            Quantity = 2,
            Product = product
        };

        var cart = new Cart
        {
            CartId = 1,
            UserId = "user-1",
            CartItems = new List<CartItem> { cartItem }
        };

        _cartRepositoryMock
            .Setup(x => x.GetByUserIdAsync("user-1"))
            .ReturnsAsync(cart);

        _cartRepositoryMock
            .Setup(x => x.GetCartItemAsync(1, 2))
            .ReturnsAsync(cartItem);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _cartService.UpdateCartItemAsync(
                "user-1",
                2,
                new UpdateCartItemDto
                {
                    Quantity = 5
                }));
    }

    // Test 9: Remove product from cart
    [Fact]
    public async Task RemoveCartItemAsync_ShouldRemoveProduct()
    {
        var product = new Product
        {
            ProductId = 2,
            ProductName = "Dell Laptop",
            SKU = "LAP001",
            Price = 55000,
            StockQuantity = 10,
            IsActive = true
        };

        var cartItem = new CartItem
        {
            CartItemId = 1,
            CartId = 1,
            ProductId = 2,
            Quantity = 2,
            Product = product
        };

        var cart = new Cart
        {
            CartId = 1,
            UserId = "user-1",
            CartItems = new List<CartItem> { cartItem }
        };

        _cartRepositoryMock
            .Setup(x => x.GetByUserIdAsync("user-1"))
            .ReturnsAsync(cart);

        _cartRepositoryMock
            .Setup(x => x.GetCartItemAsync(1, 2))
            .ReturnsAsync(cartItem);

        _cartRepositoryMock
            .Setup(x => x.RemoveCartItemAsync(cartItem))
            .Callback(() => cart.CartItems.Remove(cartItem))
            .Returns(Task.CompletedTask);

        _cartRepositoryMock
            .Setup(x => x.SaveChangesAsync())
            .ReturnsAsync(true);

        var result = await _cartService.RemoveCartItemAsync(
            "user-1",
            2);

        Assert.NotNull(result);
        Assert.Empty(result.Items);
        Assert.Equal(0, result.TotalItems);
        Assert.Equal(0, result.TotalAmount);

        _cartRepositoryMock.Verify(
            x => x.RemoveCartItemAsync(cartItem),
            Times.Once);
    }
}
