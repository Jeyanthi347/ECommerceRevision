
using ECommerceRevision_API.Data;
using ECommerceRevision_API.Models;
using ECommerceRevision_API.Repositories;
using Microsoft.EntityFrameworkCore;

namespace ECommerceRevision_Tests.RepositoryTests;

public class CartRepositoryTests
{
    // Test 1: Get cart by user ID
    [Fact]
    public async Task GetByUserIdAsync_ShouldReturnCart_WhenCartExists()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        using var context = new ApplicationDbContext(options);

        var user = new User
        {
            UserName = "customer1",
            Email = "customer1@test.com"
        };

        context.Users.Add(user);
        await context.SaveChangesAsync();

        var category = new Category
        {
            CategoryName = "Electronics"
        };

        context.Categories.Add(category);
        await context.SaveChangesAsync();

        var product = new Product
        {
            ProductName = "Dell Laptop",
            SKU = "LAP001",
            Price = 55000,
            StockQuantity = 10,
            CategoryId = category.CategoryId,
            IsActive = true
        };

        context.Products.Add(product);
        await context.SaveChangesAsync();

        var cart = new Cart
        {
            UserId = user.Id
        };

        context.Carts.Add(cart);
        await context.SaveChangesAsync();

        context.CartItems.Add(new CartItem
        {
            CartId = cart.CartId,
            ProductId = product.ProductId,
            Quantity = 2
        });

        await context.SaveChangesAsync();

        var repository = new CartRepository(context);

        var result = await repository.GetByUserIdAsync(user.Id);

        Assert.NotNull(result);
        Assert.Equal(user.Id, result.UserId);
        Assert.Single(result.CartItems);
        Assert.Equal(
            "Dell Laptop",
            result.CartItems.First().Product.ProductName);
    }

    // Test 2: Return null when cart does not exist
    [Fact]
    public async Task GetByUserIdAsync_ShouldReturnNull_WhenCartDoesNotExist()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        using var context = new ApplicationDbContext(options);

        var repository = new CartRepository(context);

        var result = await repository.GetByUserIdAsync("unknown-user");

        Assert.Null(result);
    }

    // Test 3: Get cart item by cart ID and product ID
    [Fact]
    public async Task GetCartItemAsync_ShouldReturnCartItem_WhenItemExists()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        using var context = new ApplicationDbContext(options);

        var category = new Category
        {
            CategoryName = "Electronics"
        };

        context.Categories.Add(category);
        await context.SaveChangesAsync();

        var product = new Product
        {
            ProductName = "Dell Laptop",
            SKU = "LAP001",
            Price = 55000,
            StockQuantity = 10,
            CategoryId = category.CategoryId,
            IsActive = true
        };

        context.Products.Add(product);
        await context.SaveChangesAsync();

        var user = new User
        {
            UserName = "customer2",
            Email = "customer2@test.com"
        };

        context.Users.Add(user);
        await context.SaveChangesAsync();

        var cart = new Cart
        {
            UserId = user.Id
        };

        context.Carts.Add(cart);
        await context.SaveChangesAsync();

        var cartItem = new CartItem
        {
            CartId = cart.CartId,
            ProductId = product.ProductId,
            Quantity = 3
        };

        context.CartItems.Add(cartItem);
        await context.SaveChangesAsync();

        var repository = new CartRepository(context);

        var result = await repository.GetCartItemAsync(
            cart.CartId,
            product.ProductId);

        Assert.NotNull(result);
        Assert.Equal(3, result.Quantity);
        Assert.Equal("Dell Laptop", result.Product.ProductName);
    }

    // Test 4: Return null when cart item does not exist
    [Fact]
    public async Task GetCartItemAsync_ShouldReturnNull_WhenItemDoesNotExist()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        using var context = new ApplicationDbContext(options);

        var repository = new CartRepository(context);

        var result = await repository.GetCartItemAsync(1, 99);

        Assert.Null(result);
    }

    // Test 5: Add a new cart
    [Fact]
    public async Task AddCartAsync_ShouldAddCart()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        using var context = new ApplicationDbContext(options);

        var user = new User
        {
            UserName = "customer3",
            Email = "customer3@test.com"
        };

        context.Users.Add(user);
        await context.SaveChangesAsync();

        var repository = new CartRepository(context);

        var cart = new Cart
        {
            UserId = user.Id
        };

        await repository.AddCartAsync(cart);

        var saved = await repository.SaveChangesAsync();

        Assert.True(saved);
        Assert.Equal(1, await context.Carts.CountAsync());
    }

    // Test 6: Add a new cart item
    [Fact]
    public async Task AddCartItemAsync_ShouldAddCartItem()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        using var context = new ApplicationDbContext(options);

        var category = new Category
        {
            CategoryName = "Electronics"
        };

        context.Categories.Add(category);
        await context.SaveChangesAsync();

        var product = new Product
        {
            ProductName = "Dell Laptop",
            SKU = "LAP001",
            Price = 55000,
            StockQuantity = 10,
            CategoryId = category.CategoryId,
            IsActive = true
        };

        context.Products.Add(product);
        await context.SaveChangesAsync();

        var user = new User
        {
            UserName = "customer4",
            Email = "customer4@test.com"
        };

        context.Users.Add(user);
        await context.SaveChangesAsync();

        var cart = new Cart
        {
            UserId = user.Id
        };

        context.Carts.Add(cart);
        await context.SaveChangesAsync();

        var repository = new CartRepository(context);

        var cartItem = new CartItem
        {
            CartId = cart.CartId,
            ProductId = product.ProductId,
            Quantity = 2
        };

        await repository.AddCartItemAsync(cartItem);

        var saved = await repository.SaveChangesAsync();

        Assert.True(saved);
        Assert.Equal(1, await context.CartItems.CountAsync());
    }

    // Test 7: Update cart item quantity
    [Fact]
    public async Task UpdateCartItemAsync_ShouldUpdateQuantity()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        using var context = new ApplicationDbContext(options);

        var category = new Category
        {
            CategoryName = "Electronics"
        };

        context.Categories.Add(category);
        await context.SaveChangesAsync();

        var product = new Product
        {
            ProductName = "Dell Laptop",
            SKU = "LAP001",
            Price = 55000,
            StockQuantity = 10,
            CategoryId = category.CategoryId,
            IsActive = true
        };

        context.Products.Add(product);
        await context.SaveChangesAsync();

        var user = new User
        {
            UserName = "customer5",
            Email = "customer5@test.com"
        };

        context.Users.Add(user);
        await context.SaveChangesAsync();

        var cart = new Cart
        {
            UserId = user.Id
        };

        context.Carts.Add(cart);
        await context.SaveChangesAsync();

        var cartItem = new CartItem
        {
            CartId = cart.CartId,
            ProductId = product.ProductId,
            Quantity = 2
        };

        context.CartItems.Add(cartItem);
        await context.SaveChangesAsync();

        var repository = new CartRepository(context);

        cartItem.Quantity = 5;

        await repository.UpdateCartItemAsync(cartItem);

        var saved = await repository.SaveChangesAsync();

        Assert.True(saved);

        var updatedItem = await context.CartItems.FindAsync(
            cartItem.CartItemId);

        Assert.NotNull(updatedItem);
        Assert.Equal(5, updatedItem.Quantity);
    }

    // Test 8: Remove cart item
    [Fact]
    public async Task RemoveCartItemAsync_ShouldRemoveCartItem()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        using var context = new ApplicationDbContext(options);

        var category = new Category
        {
            CategoryName = "Electronics"
        };

        context.Categories.Add(category);
        await context.SaveChangesAsync();

        var product = new Product
        {
            ProductName = "Dell Laptop",
            SKU = "LAP001",
            Price = 55000,
            StockQuantity = 10,
            CategoryId = category.CategoryId,
            IsActive = true
        };

        context.Products.Add(product);
        await context.SaveChangesAsync();

        var user = new User
        {
            UserName = "customer6",
            Email = "customer6@test.com"
        };

        context.Users.Add(user);
        await context.SaveChangesAsync();

        var cart = new Cart
        {
            UserId = user.Id
        };

        context.Carts.Add(cart);
        await context.SaveChangesAsync();

        var cartItem = new CartItem
        {
            CartId = cart.CartId,
            ProductId = product.ProductId,
            Quantity = 2
        };

        context.CartItems.Add(cartItem);
        await context.SaveChangesAsync();

        var repository = new CartRepository(context);

        await repository.RemoveCartItemAsync(cartItem);

        var saved = await repository.SaveChangesAsync();

        Assert.True(saved);
        Assert.Equal(0, await context.CartItems.CountAsync());
    }
}
