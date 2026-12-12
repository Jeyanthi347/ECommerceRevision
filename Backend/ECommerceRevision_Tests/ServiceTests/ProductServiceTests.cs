
using ECommerceRevision_API.DTOs.Product;
using ECommerceRevision_API.Models;
using ECommerceRevision_API.Repositories.Interfaces;
using ECommerceRevision_API.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace ECommerceRevision_Tests.ServiceTests;

public class ProductServiceTests
{
    private readonly Mock<IProductRepository> _productRepositoryMock;
    private readonly ProductService _productService;

    // Create a fresh mock repository and service for every test.
    public ProductServiceTests()
    {
        _productRepositoryMock = new Mock<IProductRepository>();

        _productService = new ProductService(
            _productRepositoryMock.Object,
            NullLogger<ProductService>.Instance);
    }

    // Reusable category test data.
    private static Category CreateCategory()
    {
        return new Category
        {
            CategoryId = 1,
            CategoryName = "Electronics"
        };
    }

    // Reusable product test data.
    private static Product CreateProduct()
    {
        return new Product
        {
            ProductId = 1,
            ProductName = "Laptop",
            SKU = "LAP001",
            Price = 50000,
            StockQuantity = 10,
            CategoryId = 1,
            IsActive = true,
            Category = CreateCategory()
        };
    }

    // TEST 1: Get all products.
    [Fact]
    public async Task GetAllAsync_ShouldReturnAllProducts()
    {
        var products = new List<Product>
        {
            CreateProduct(),
            new()
            {
                ProductId = 2,
                ProductName = "Mobile",
                SKU = "MOB001",
                Price = 20000,
                StockQuantity = 15,
                CategoryId = 1,
                Category = CreateCategory()
            }
        };

        _productRepositoryMock
            .Setup(repository => repository.GetAllAsync())
            .ReturnsAsync(products);

        var result = await _productService.GetAllAsync();

        Assert.Equal(2, result.Count);
        Assert.Equal("Laptop", result[0].ProductName);
        Assert.Equal("Mobile", result[1].ProductName);
        Assert.Equal("Electronics", result[0].CategoryName);
    }

    // TEST 2: Get a product when it exists.
    [Fact]
    public async Task GetByIdAsync_ShouldReturnProduct_WhenProductExists()
    {
        var product = CreateProduct();

        _productRepositoryMock
            .Setup(repository => repository.GetByIdAsync(1))
            .ReturnsAsync(product);

        var result = await _productService.GetByIdAsync(1);

        Assert.NotNull(result);
        Assert.Equal(1, result.ProductId);
        Assert.Equal("Laptop", result.ProductName);
        Assert.Equal("Electronics", result.CategoryName);
    }

    // TEST 3: Return null when the product does not exist.
    [Fact]
    public async Task GetByIdAsync_ShouldReturnNull_WhenProductDoesNotExist()
    {
        _productRepositoryMock
            .Setup(repository => repository.GetByIdAsync(100))
            .ReturnsAsync((Product?)null);

        var result = await _productService.GetByIdAsync(100);

        Assert.Null(result);
    }

    // TEST 4: Create a product and its Inventory successfully.
    [Fact]
    public async Task CreateAsync_ShouldCreateProductAndInventory_WhenDataIsValid()
    {
        var dto = new CreateProductDto
        {
            ProductName = "Laptop",
            Description = "Business laptop",
            SKU = "LAP001",
            Price = 50000,
            StockQuantity = 10,
            CategoryId = 1
        };

        Product? capturedProduct = null;

        _productRepositoryMock
            .Setup(repository => repository.CategoryExistsAsync(1))
            .ReturnsAsync(true);

        _productRepositoryMock
            .Setup(repository => repository.GetBySkuAsync("LAP001"))
            .ReturnsAsync((Product?)null);

        _productRepositoryMock
            .Setup(repository => repository.AddAsync(It.IsAny<Product>()))
            .Callback<Product>(product =>
            {
                capturedProduct = product;
                product.ProductId = 1;
            })
            .Returns(Task.CompletedTask);

        _productRepositoryMock
            .Setup(repository => repository.SaveChangesAsync())
            .ReturnsAsync(true);

        _productRepositoryMock
            .Setup(repository => repository.GetByIdAsync(1))
            .ReturnsAsync(() =>
            {
                capturedProduct!.Category = CreateCategory();
                return capturedProduct;
            });

        var result = await _productService.CreateAsync(dto);

        // Product assertions.
        Assert.Equal(1, result.ProductId);
        Assert.Equal("Laptop", result.ProductName);
        Assert.Equal("LAP001", result.SKU);
        Assert.Equal("Electronics", result.CategoryName);
        Assert.True(result.IsActive);
        Assert.Equal(10, result.StockQuantity);

        // Inventory assertions.
        Assert.NotNull(capturedProduct);
        Assert.NotNull(capturedProduct.Inventory);

        Assert.Equal(10, capturedProduct.Inventory.AvailableStock);
        Assert.Equal(5, capturedProduct.Inventory.ReorderLevel);
        Assert.NotEqual(
            default,
            capturedProduct.Inventory.LastUpdated);

        _productRepositoryMock.Verify(
            repository => repository.AddAsync(It.IsAny<Product>()),
            Times.Once);

        _productRepositoryMock.Verify(
            repository => repository.SaveChangesAsync(),
            Times.Once);
    }

    // TEST 5: Reject creation when the SKU already exists.
    [Fact]
    public async Task CreateAsync_ShouldThrowException_WhenSkuAlreadyExists()
    {
        var dto = new CreateProductDto
        {
            ProductName = "Laptop",
            SKU = "LAP001",
            Price = 50000,
            StockQuantity = 10,
            CategoryId = 1
        };

        _productRepositoryMock
            .Setup(repository => repository.CategoryExistsAsync(1))
            .ReturnsAsync(true);

        _productRepositoryMock
            .Setup(repository => repository.GetBySkuAsync("LAP001"))
            .ReturnsAsync(new Product
            {
                ProductId = 1,
                ProductName = "Existing Laptop",
                SKU = "LAP001"
            });

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _productService.CreateAsync(dto));

        Assert.Equal(
            "A product with this SKU already exists.",
            exception.Message);

        _productRepositoryMock.Verify(
            repository => repository.AddAsync(It.IsAny<Product>()),
            Times.Never);
    }

    // TEST 6: Reject creation when the selected category does not exist.
    [Fact]
    public async Task CreateAsync_ShouldThrowException_WhenCategoryDoesNotExist()
    {
        var dto = new CreateProductDto
        {
            ProductName = "Laptop",
            SKU = "LAP001",
            Price = 50000,
            StockQuantity = 10,
            CategoryId = 100
        };

        _productRepositoryMock
            .Setup(repository => repository.CategoryExistsAsync(100))
            .ReturnsAsync(false);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _productService.CreateAsync(dto));

        Assert.Equal(
            "The selected category does not exist.",
            exception.Message);

        _productRepositoryMock.Verify(
            repository => repository.GetBySkuAsync(It.IsAny<string>()),
            Times.Never);

        _productRepositoryMock.Verify(
            repository => repository.AddAsync(It.IsAny<Product>()),
            Times.Never);
    }

    // TEST 7: Update product and synchronize Inventory stock.
    [Fact]
    public async Task UpdateAsync_ShouldUpdateProductAndInventory_WhenProductExists()
    {
        var product = CreateProduct();

        product.Inventory = new Inventory
        {
            InventoryId = 1,
            ProductId = 1,
            AvailableStock = 10,
            ReorderLevel = 5,
            LastUpdated = DateTime.UtcNow.AddDays(-1)
        };

        var dto = new UpdateProductDto
        {
            ProductName = "Updated Laptop",
            Description = "Updated description",
            SKU = "LAP002",
            Price = 55000,
            StockQuantity = 20,
            CategoryId = 1,
            IsActive = true
        };

        _productRepositoryMock
            .Setup(repository => repository.GetByIdAsync(1))
            .ReturnsAsync(product);

        _productRepositoryMock
            .Setup(repository => repository.CategoryExistsAsync(1))
            .ReturnsAsync(true);

        _productRepositoryMock
            .Setup(repository => repository.GetBySkuAsync("LAP002"))
            .ReturnsAsync((Product?)null);

        _productRepositoryMock
            .Setup(repository => repository.UpdateAsync(It.IsAny<Product>()))
            .Returns(Task.CompletedTask);

        _productRepositoryMock
            .Setup(repository => repository.SaveChangesAsync())
            .ReturnsAsync(true);

        var result = await _productService.UpdateAsync(1, dto);

        Assert.NotNull(result);

        // Product assertions.
        Assert.Equal("Updated Laptop", result.ProductName);
        Assert.Equal("LAP002", result.SKU);
        Assert.Equal(55000, result.Price);
        Assert.Equal(20, result.StockQuantity);

        // Inventory synchronization assertions.
        Assert.Equal(20, product.Inventory.AvailableStock);
        Assert.Equal(5, product.Inventory.ReorderLevel);
        Assert.True(
            product.Inventory.LastUpdated >=
            DateTime.UtcNow.AddMinutes(-1));

        _productRepositoryMock.Verify(
            repository => repository.UpdateAsync(product),
            Times.Once);
    }

    // TEST 8: Initialize Inventory when an existing product has no Inventory.
    [Fact]
    public async Task UpdateAsync_ShouldCreateInventory_WhenInventoryDoesNotExist()
    {
        var product = CreateProduct();

        product.Inventory = null!;

        var dto = new UpdateProductDto
        {
            ProductName = "Updated Laptop",
            Description = "Updated description",
            SKU = "LAP002",
            Price = 55000,
            StockQuantity = 25,
            CategoryId = 1,
            IsActive = true
        };

        _productRepositoryMock
            .Setup(repository => repository.GetByIdAsync(1))
            .ReturnsAsync(product);

        _productRepositoryMock
            .Setup(repository => repository.CategoryExistsAsync(1))
            .ReturnsAsync(true);

        _productRepositoryMock
            .Setup(repository => repository.GetBySkuAsync("LAP002"))
            .ReturnsAsync((Product?)null);

        _productRepositoryMock
            .Setup(repository => repository.UpdateAsync(It.IsAny<Product>()))
            .Returns(Task.CompletedTask);

        _productRepositoryMock
            .Setup(repository => repository.SaveChangesAsync())
            .ReturnsAsync(true);

        var result = await _productService.UpdateAsync(1, dto);

        Assert.NotNull(result);
        Assert.NotNull(product.Inventory);

        Assert.Equal(1, product.Inventory.ProductId);
        Assert.Equal(25, product.Inventory.AvailableStock);
        Assert.Equal(5, product.Inventory.ReorderLevel);
        Assert.NotEqual(
            default,
            product.Inventory.LastUpdated);
    }

    // TEST 9: Return null when updating a non-existing product.
    [Fact]
    public async Task UpdateAsync_ShouldReturnNull_WhenProductDoesNotExist()
    {
        var dto = new UpdateProductDto
        {
            ProductName = "Updated Laptop",
            SKU = "LAP002",
            Price = 55000,
            StockQuantity = 20,
            CategoryId = 1,
            IsActive = true
        };

        _productRepositoryMock
            .Setup(repository => repository.GetByIdAsync(100))
            .ReturnsAsync((Product?)null);

        var result = await _productService.UpdateAsync(100, dto);

        Assert.Null(result);

        _productRepositoryMock.Verify(
            repository => repository.UpdateAsync(It.IsAny<Product>()),
            Times.Never);
    }

    // TEST 10: Reject update when another product has the same SKU.
    [Fact]
    public async Task UpdateAsync_ShouldThrowException_WhenSkuAlreadyExists()
    {
        var product = CreateProduct();

        var dto = new UpdateProductDto
        {
            ProductName = "Updated Laptop",
            SKU = "MOB001",
            Price = 55000,
            StockQuantity = 20,
            CategoryId = 1,
            IsActive = true
        };

        _productRepositoryMock
            .Setup(repository => repository.GetByIdAsync(1))
            .ReturnsAsync(product);

        _productRepositoryMock
            .Setup(repository => repository.CategoryExistsAsync(1))
            .ReturnsAsync(true);

        _productRepositoryMock
            .Setup(repository => repository.GetBySkuAsync("MOB001"))
            .ReturnsAsync(new Product
            {
                ProductId = 2,
                ProductName = "Mobile",
                SKU = "MOB001"
            });

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _productService.UpdateAsync(1, dto));

        Assert.Equal(
            "A product with this SKU already exists.",
            exception.Message);

        _productRepositoryMock.Verify(
            repository => repository.UpdateAsync(It.IsAny<Product>()),
            Times.Never);
    }

    // TEST 11: Delete an existing product successfully.
    [Fact]
    public async Task DeleteAsync_ShouldDeleteProduct_WhenProductExists()
    {
        var product = CreateProduct();

        _productRepositoryMock
            .Setup(repository => repository.GetByIdAsync(1))
            .ReturnsAsync(product);

        _productRepositoryMock
            .Setup(repository => repository.DeleteAsync(product))
            .Returns(Task.CompletedTask);

        _productRepositoryMock
            .Setup(repository => repository.SaveChangesAsync())
            .ReturnsAsync(true);

        var result = await _productService.DeleteAsync(1);

        Assert.True(result);

        _productRepositoryMock.Verify(
            repository => repository.DeleteAsync(product),
            Times.Once);
    }

    // TEST 12: Return false when deleting a non-existing product.
    [Fact]
    public async Task DeleteAsync_ShouldReturnFalse_WhenProductDoesNotExist()
    {
        _productRepositoryMock
            .Setup(repository => repository.GetByIdAsync(100))
            .ReturnsAsync((Product?)null);

        var result = await _productService.DeleteAsync(100);

        Assert.False(result);

        _productRepositoryMock.Verify(
            repository => repository.DeleteAsync(It.IsAny<Product>()),
            Times.Never);
    }

    // TEST 13: Search products and return paginated results.
    [Fact]
    public async Task SearchAsync_ShouldReturnPagedProducts()
    {
        var products = new List<Product>
        {
            CreateProduct(),
            new()
            {
                ProductId = 2,
                ProductName = "Mobile",
                SKU = "MOB001",
                Price = 20000,
                StockQuantity = 15,
                CategoryId = 1,
                IsActive = true,
                Category = CreateCategory()
            }
        };

        var searchDto = new ProductSearchDto
        {
            SearchTerm = "Laptop",
            PageNumber = 1,
            PageSize = 2
        };

        _productRepositoryMock
            .Setup(repository => repository.SearchAsync(searchDto))
            .ReturnsAsync((products, 2));

        var result = await _productService.SearchAsync(searchDto);

        Assert.Equal(2, result.Products.Count);
        Assert.Equal("Laptop", result.Products[0].ProductName);
        Assert.Equal("Mobile", result.Products[1].ProductName);
        Assert.Equal("Electronics", result.Products[0].CategoryName);

        Assert.Equal(1, result.PageNumber);
        Assert.Equal(2, result.PageSize);
        Assert.Equal(2, result.TotalRecords);
        Assert.Equal(1, result.TotalPages);
        Assert.False(result.HasPreviousPage);
        Assert.False(result.HasNextPage);
    }

    // TEST 14: Reject search when minimum price exceeds maximum price.
    [Fact]
    public async Task SearchAsync_ShouldThrowException_WhenMinPriceExceedsMaxPrice()
    {
        var searchDto = new ProductSearchDto
        {
            MinPrice = 50000,
            MaxPrice = 10000
        };

        var exception = await Assert.ThrowsAsync<ArgumentException>(
            () => _productService.SearchAsync(searchDto));

        Assert.Equal(
            "Minimum price cannot be greater than maximum price.",
            exception.Message);

        _productRepositoryMock.Verify(
            repository => repository.SearchAsync(It.IsAny<ProductSearchDto>()),
            Times.Never);
    }

    // TEST 15: Reject search when category ID is invalid.
    [Fact]
    public async Task SearchAsync_ShouldThrowException_WhenCategoryIdIsInvalid()
    {
        var searchDto = new ProductSearchDto
        {
            CategoryId = 0
        };

        var exception = await Assert.ThrowsAsync<ArgumentException>(
            () => _productService.SearchAsync(searchDto));

        Assert.Equal(
            "Category ID must be greater than zero.",
            exception.Message);

        _productRepositoryMock.Verify(
            repository => repository.SearchAsync(It.IsAny<ProductSearchDto>()),
            Times.Never);
    }

    // TEST 16: Calculate pagination details correctly.
    [Fact]
    public async Task SearchAsync_ShouldCalculatePaginationCorrectly()
    {
        var products = new List<Product>
        {
            new()
            {
                ProductId = 3,
                ProductName = "Tablet",
                SKU = "TAB001",
                Price = 30000,
                StockQuantity = 10,
                CategoryId = 1,
                IsActive = true,
                Category = CreateCategory()
            }
        };

        var searchDto = new ProductSearchDto
        {
            PageNumber = 2,
            PageSize = 1
        };

        _productRepositoryMock
            .Setup(repository => repository.SearchAsync(searchDto))
            .ReturnsAsync((products, 3));

        var result = await _productService.SearchAsync(searchDto);

        Assert.Single(result.Products);
        Assert.Equal(2, result.PageNumber);
        Assert.Equal(1, result.PageSize);
        Assert.Equal(3, result.TotalRecords);
        Assert.Equal(3, result.TotalPages);
        Assert.True(result.HasPreviousPage);
        Assert.True(result.HasNextPage);
    }
}
