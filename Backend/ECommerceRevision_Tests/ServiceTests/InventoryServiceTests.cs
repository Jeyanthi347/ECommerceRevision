using ECommerceRevision_API.Models;
using ECommerceRevision_API.Repositories.Interfaces;
using ECommerceRevision_API.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace ECommerceRevision_Tests.ServiceTests;

public class InventoryServiceTests
{
    private readonly Mock<IInventoryRepository> _inventoryRepositoryMock;
    private readonly InventoryService _inventoryService;

    // Create a fresh mock repository and service for every test.
    public InventoryServiceTests()
    {
        _inventoryRepositoryMock = new Mock<IInventoryRepository>();

        _inventoryService = new InventoryService(
            _inventoryRepositoryMock.Object,
            NullLogger<InventoryService>.Instance);
    }

    // Create sample inventory data for testing.
    private static Inventory CreateInventory(
        int availableStock = 15,
        int reorderLevel = 5)
    {
        var product = new Product
        {
            ProductId = 1,
            ProductName = "Dell Inspiron Laptop",
            SKU = "LAP001",
            StockQuantity = availableStock
        };

        return new Inventory
        {
            InventoryId = 1,
            ProductId = 1,
            AvailableStock = availableStock,
            ReorderLevel = reorderLevel,
            LastUpdated = DateTime.UtcNow,
            Product = product
        };
    }

    // Test 1: Retrieve all inventory records.
    [Fact]
    public async Task GetAllAsync_ShouldReturnAllInventoryRecords()
    {
        // Arrange
        var inventories = new List<Inventory>
        {
            CreateInventory(15, 5),
            new Inventory
            {
                InventoryId = 2,
                ProductId = 2,
                AvailableStock = 4,
                ReorderLevel = 5,
                LastUpdated = DateTime.UtcNow,
                Product = new Product
                {
                    ProductId = 2,
                    ProductName = "Keyboard",
                    SKU = "KEY001",
                    StockQuantity = 4
                }
            }
        };

        _inventoryRepositoryMock
            .Setup(repository => repository.GetAllAsync())
            .ReturnsAsync(inventories);

        // Act
        var result = await _inventoryService.GetAllAsync();

        // Assert
        Assert.Equal(2, result.Count);
        Assert.Equal("Dell Inspiron Laptop", result[0].ProductName);
        Assert.Equal("LAP001", result[0].SKU);
        Assert.Equal(15, result[0].AvailableStock);
        Assert.True(result[1].IsLowStock);

        _inventoryRepositoryMock.Verify(
            repository => repository.GetAllAsync(),
            Times.Once);
    }

    // Test 2: Retrieve inventory using a valid inventory ID.
    [Fact]
    public async Task GetByIdAsync_ShouldReturnInventory_WhenInventoryExists()
    {
        // Arrange
        var inventory = CreateInventory();

        _inventoryRepositoryMock
            .Setup(repository => repository.GetByIdAsync(1))
            .ReturnsAsync(inventory);

        // Act
        var result = await _inventoryService.GetByIdAsync(1);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(1, result.InventoryId);
        Assert.Equal("Dell Inspiron Laptop", result.ProductName);
        Assert.Equal(15, result.AvailableStock);

        _inventoryRepositoryMock.Verify(
            repository => repository.GetByIdAsync(1),
            Times.Once);
    }

    // Test 3: Reject an invalid inventory ID.
    [Fact]
    public async Task GetByIdAsync_ShouldThrowException_WhenIdIsInvalid()
    {
        // Arrange
        int invalidId = 0;

        // Act
        var exception = await Assert.ThrowsAsync<ArgumentException>(
            () => _inventoryService.GetByIdAsync(invalidId));

        // Assert
        Assert.Equal(
            "Inventory ID must be greater than zero.",
            exception.Message);

        _inventoryRepositoryMock.Verify(
            repository => repository.GetByIdAsync(It.IsAny<int>()),
            Times.Never);
    }

    // Test 4: Retrieve low-stock inventory records.
    [Fact]
    public async Task GetLowStockAsync_ShouldReturnLowStockProducts()
    {
        // Arrange
        var inventories = new List<Inventory>
        {
            CreateInventory(4, 5)
        };

        _inventoryRepositoryMock
            .Setup(repository => repository.GetLowStockAsync())
            .ReturnsAsync(inventories);

        // Act
        var result = await _inventoryService.GetLowStockAsync();

        // Assert
        Assert.Single(result);
        Assert.Equal(4, result[0].AvailableStock);
        Assert.Equal(5, result[0].ReorderLevel);
        Assert.True(result[0].IsLowStock);
        Assert.False(result[0].IsOutOfStock);
    }

    // Test 5: Retrieve out-of-stock inventory records.
    [Fact]
    public async Task GetOutOfStockAsync_ShouldReturnOutOfStockProducts()
    {
        // Arrange
        var inventories = new List<Inventory>
        {
            CreateInventory(0, 5)
        };

        _inventoryRepositoryMock
            .Setup(repository => repository.GetOutOfStockAsync())
            .ReturnsAsync(inventories);

        // Act
        var result = await _inventoryService.GetOutOfStockAsync();

        // Assert
        Assert.Single(result);
        Assert.Equal(0, result[0].AvailableStock);
        Assert.True(result[0].IsOutOfStock);
        Assert.False(result[0].IsLowStock);
    }

    // Test 6: Increase stock successfully.
    [Fact]
    public async Task AdjustStockAsync_ShouldIncreaseStock_WhenQuantityIsPositive()
    {
        // Arrange
        var inventory = CreateInventory(15, 5);

        _inventoryRepositoryMock
            .Setup(repository => repository.GetByProductIdAsync(1))
            .ReturnsAsync(inventory);

        // Act
        var result = await _inventoryService.AdjustStockAsync(
            1,
            10,
            "New stock received");

        // Assert
        Assert.NotNull(result);
        Assert.Equal(25, result.AvailableStock);
        Assert.Equal(25, inventory.AvailableStock);
        Assert.Equal(25, inventory.Product.StockQuantity);

        _inventoryRepositoryMock.Verify(
            repository => repository.SaveChangesAsync(),
            Times.Once);
    }

    // Test 7: Decrease stock successfully.
    [Fact]
    public async Task AdjustStockAsync_ShouldDecreaseStock_WhenQuantityIsNegative()
    {
        // Arrange
        var inventory = CreateInventory(15, 5);

        _inventoryRepositoryMock
            .Setup(repository => repository.GetByProductIdAsync(1))
            .ReturnsAsync(inventory);

        // Act
        var result = await _inventoryService.AdjustStockAsync(
            1,
            -5,
            "Damaged stock");

        // Assert
        Assert.NotNull(result);
        Assert.Equal(10, result.AvailableStock);
        Assert.Equal(10, inventory.AvailableStock);
        Assert.Equal(10, inventory.Product.StockQuantity);

        _inventoryRepositoryMock.Verify(
            repository => repository.SaveChangesAsync(),
            Times.Once);
    }

    // Test 8: Reject zero stock adjustment.
    [Fact]
    public async Task AdjustStockAsync_ShouldThrowException_WhenQuantityIsZero()
    {
        // Arrange
        int productId = 1;

        // Act
        var exception = await Assert.ThrowsAsync<ArgumentException>(
            () => _inventoryService.AdjustStockAsync(
                productId,
                0,
                "Invalid adjustment"));

        // Assert
        Assert.Equal(
            "Stock adjustment quantity cannot be zero.",
            exception.Message);

        _inventoryRepositoryMock.Verify(
            repository => repository.GetByProductIdAsync(It.IsAny<int>()),
            Times.Never);

        _inventoryRepositoryMock.Verify(
            repository => repository.SaveChangesAsync(),
            Times.Never);
    }

    // Test 9: Reject an invalid product ID.
    [Fact]
    public async Task AdjustStockAsync_ShouldThrowException_WhenProductIdIsInvalid()
    {
        // Arrange
        int invalidProductId = 0;

        // Act
        var exception = await Assert.ThrowsAsync<ArgumentException>(
            () => _inventoryService.AdjustStockAsync(
                invalidProductId,
                5,
                "Invalid product"));

        // Assert
        Assert.Equal(
            "Product ID must be greater than zero.",
            exception.Message);

        _inventoryRepositoryMock.Verify(
            repository => repository.GetByProductIdAsync(It.IsAny<int>()),
            Times.Never);
    }

    // Test 10: Return null when inventory does not exist.
    [Fact]
    public async Task AdjustStockAsync_ShouldReturnNull_WhenInventoryDoesNotExist()
    {
        // Arrange
        _inventoryRepositoryMock
            .Setup(repository => repository.GetByProductIdAsync(999))
            .ReturnsAsync((Inventory?)null);

        // Act
        var result = await _inventoryService.AdjustStockAsync(
            999,
            5,
            "Test missing inventory");

        // Assert
        Assert.Null(result);

        _inventoryRepositoryMock.Verify(
            repository => repository.SaveChangesAsync(),
            Times.Never);
    }

    // Test 11: Prevent stock from becoming negative.
    [Fact]
    public async Task AdjustStockAsync_ShouldThrowException_WhenStockBecomesNegative()
    {
        // Arrange
        var inventory = CreateInventory(5, 2);

        _inventoryRepositoryMock
            .Setup(repository => repository.GetByProductIdAsync(1))
            .ReturnsAsync(inventory);

        // Act
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _inventoryService.AdjustStockAsync(
                1,
                -10,
                "Insufficient stock test"));

        // Assert
        Assert.Equal(
            "Insufficient stock. Available stock cannot become negative.",
            exception.Message);

        Assert.Equal(5, inventory.AvailableStock);
        Assert.Equal(5, inventory.Product.StockQuantity);

        _inventoryRepositoryMock.Verify(
            repository => repository.SaveChangesAsync(),
            Times.Never);
    }

    // Test 12: Prevent integer overflow during stock adjustment.
    [Fact]
    public async Task AdjustStockAsync_ShouldThrowException_WhenStockExceedsMaximumValue()
    {
        // Arrange
        var inventory = CreateInventory(int.MaxValue, 5);

        _inventoryRepositoryMock
            .Setup(repository => repository.GetByProductIdAsync(1))
            .ReturnsAsync(inventory);

        // Act
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _inventoryService.AdjustStockAsync(
                1,
                1,
                "Overflow test"));

        // Assert
        Assert.Equal(
            "Stock adjustment exceeds the maximum supported quantity.",
            exception.Message);

        Assert.Equal(int.MaxValue, inventory.AvailableStock);
        Assert.Equal(int.MaxValue, inventory.Product.StockQuantity);

        _inventoryRepositoryMock.Verify(
            repository => repository.SaveChangesAsync(),
            Times.Never);
    }
}