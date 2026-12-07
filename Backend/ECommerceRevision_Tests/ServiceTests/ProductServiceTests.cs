
using ECommerceRevision_API.DTOs.Product;
using ECommerceRevision_API.Models;
using ECommerceRevision_API.Repositories.Interfaces;
using ECommerceRevision_API.Services;
using Moq;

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
            _productRepositoryMock.Object);
    }

    // TEST 1: Get all products.
    [Fact]
    public async Task GetAllAsync_ShouldReturnAllProducts()
    {
        // Arrange: Prepare sample product data.
        var products = new List<Product>
        {
            new()
            {
                ProductId = 1,
                ProductName = "Laptop",
                SKU = "LAP001",
                Price = 50000,
                StockQuantity = 10,
                CategoryId = 1,
                Category = new Category
                {
                    CategoryId = 1,
                    CategoryName = "Electronics"
                }
            },
            new()
            {
                ProductId = 2,
                ProductName = "Mobile",
                SKU = "MOB001",
                Price = 20000,
                StockQuantity = 15,
                CategoryId = 1,
                Category = new Category
                {
                    CategoryId = 1,
                    CategoryName = "Electronics"
                }
            }
        };

        // Configure repository to return the sample products.
        _productRepositoryMock
            .Setup(repository => repository.GetAllAsync())
            .ReturnsAsync(products);

        // Act: Retrieve all products.
        var result = await _productService.GetAllAsync();

        // Assert: Verify the returned products.
        Assert.Equal(2, result.Count);
        Assert.Equal("Laptop", result[0].ProductName);
        Assert.Equal("Mobile", result[1].ProductName);
        Assert.Equal("Electronics", result[0].CategoryName);
    }

    // TEST 2: Get a product when it exists.
    [Fact]
    public async Task GetByIdAsync_ShouldReturnProduct_WhenProductExists()
    {
        // Arrange: Prepare an existing product.
        var product = new Product
        {
            ProductId = 1,
            ProductName = "Laptop",
            SKU = "LAP001",
            Price = 50000,
            StockQuantity = 10,
            CategoryId = 1,
            Category = new Category
            {
                CategoryId = 1,
                CategoryName = "Electronics"
            }
        };

        _productRepositoryMock
            .Setup(repository => repository.GetByIdAsync(1))
            .ReturnsAsync(product);

        // Act: Retrieve the product.
        var result = await _productService.GetByIdAsync(1);

        // Assert: Verify product details.
        Assert.NotNull(result);
        Assert.Equal(1, result.ProductId);
        Assert.Equal("Laptop", result.ProductName);
        Assert.Equal("Electronics", result.CategoryName);
    }

    // TEST 3: Return null when the product does not exist.
    [Fact]
    public async Task GetByIdAsync_ShouldReturnNull_WhenProductDoesNotExist()
    {
        // Arrange: Simulate a product that does not exist.
        _productRepositoryMock
            .Setup(repository => repository.GetByIdAsync(100))
            .ReturnsAsync((Product?)null);

        // Act: Search for the product.
        var result = await _productService.GetByIdAsync(100);

        // Assert: Verify that the result is null.
        Assert.Null(result);
    }

    // TEST 4: Create a product successfully.
    [Fact]
    public async Task CreateAsync_ShouldCreateProduct_WhenDataIsValid()
    {
        // Arrange: Prepare product creation data.
        var dto = new CreateProductDto
        {
            ProductName = "Laptop",
            Description = "Business laptop",
            SKU = "LAP001",
            Price = 50000,
            StockQuantity = 10,
            CategoryId = 1
        };

        // Verify that the selected category exists.
        _productRepositoryMock
            .Setup(repository => repository.CategoryExistsAsync(1))
            .ReturnsAsync(true);

        // No existing product has this SKU.
        _productRepositoryMock
            .Setup(repository => repository.GetBySkuAsync("LAP001"))
            .ReturnsAsync((Product?)null);

        // Simulate adding the product and generating its ID.
        _productRepositoryMock
            .Setup(repository => repository.AddAsync(It.IsAny<Product>()))
            .Callback<Product>(product => product.ProductId = 1)
            .Returns(Task.CompletedTask);

        // Simulate successful database save.
        _productRepositoryMock
            .Setup(repository => repository.SaveChangesAsync())
            .ReturnsAsync(true);

        // Return the created product when the service reloads it.
        _productRepositoryMock
            .Setup(repository => repository.GetByIdAsync(1))
            .ReturnsAsync(new Product
            {
                ProductId = 1,
                ProductName = "Laptop",
                Description = "Business laptop",
                SKU = "LAP001",
                Price = 50000,
                StockQuantity = 10,
                CategoryId = 1,
                IsActive = true,
                Category = new Category
                {
                    CategoryId = 1,
                    CategoryName = "Electronics"
                }
            });

        // Act: Create the product.
        var result = await _productService.CreateAsync(dto);

        // Assert: Verify the created product.
        Assert.Equal(1, result.ProductId);
        Assert.Equal("Laptop", result.ProductName);
        Assert.Equal("LAP001", result.SKU);
        Assert.Equal("Electronics", result.CategoryName);
        Assert.True(result.IsActive);

        _productRepositoryMock.Verify(
            repository => repository.AddAsync(It.IsAny<Product>()),
            Times.Once);
    }

    // TEST 5: Reject creation when the SKU already exists.
    [Fact]
    public async Task CreateAsync_ShouldThrowException_WhenSkuAlreadyExists()
    {
        // Arrange: Prepare product data with an existing SKU.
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

        // Simulate an existing product with the same SKU.
        _productRepositoryMock
            .Setup(repository => repository.GetBySkuAsync("LAP001"))
            .ReturnsAsync(new Product
            {
                ProductId = 1,
                ProductName = "Existing Laptop",
                SKU = "LAP001"
            });

        // Act: Attempt to create a duplicate product.
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _productService.CreateAsync(dto));

        // Assert: Verify the expected error message.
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
        // Arrange: Prepare product data with an invalid category ID.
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

        // Act: Attempt to create the product.
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _productService.CreateAsync(dto));

        // Assert: Verify the expected error message.
        Assert.Equal(
            "The selected category does not exist.",
            exception.Message);

        // SKU lookup and product insertion should not happen.
        _productRepositoryMock.Verify(
            repository => repository.GetBySkuAsync(It.IsAny<string>()),
            Times.Never);

        _productRepositoryMock.Verify(
            repository => repository.AddAsync(It.IsAny<Product>()),
            Times.Never);
    }

    // TEST 7: Update an existing product successfully.
    [Fact]
    public async Task UpdateAsync_ShouldUpdateProduct_WhenProductExists()
    {
        // Arrange: Prepare an existing product.
        var product = new Product
        {
            ProductId = 1,
            ProductName = "Laptop",
            SKU = "LAP001",
            Price = 50000,
            StockQuantity = 10,
            CategoryId = 1,
            IsActive = true,
            Category = new Category
            {
                CategoryId = 1,
                CategoryName = "Electronics"
            }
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

        // Act: Update the product.
        var result = await _productService.UpdateAsync(1, dto);

        // Assert: Verify the updated product details.
        Assert.NotNull(result);
        Assert.Equal("Updated Laptop", result.ProductName);
        Assert.Equal("LAP002", result.SKU);
        Assert.Equal(55000, result.Price);
        Assert.Equal(20, result.StockQuantity);

        _productRepositoryMock.Verify(
            repository => repository.UpdateAsync(product),
            Times.Once);
    }

    // TEST 8: Return null when updating a non-existing product.
    [Fact]
    public async Task UpdateAsync_ShouldReturnNull_WhenProductDoesNotExist()
    {
        // Arrange: Prepare update data.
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

        // Act: Attempt to update the missing product.
        var result = await _productService.UpdateAsync(100, dto);

        // Assert: Verify that the result is null.
        Assert.Null(result);

        _productRepositoryMock.Verify(
            repository => repository.UpdateAsync(It.IsAny<Product>()),
            Times.Never);
    }

    // TEST 9: Reject update when another product has the same SKU.
    [Fact]
    public async Task UpdateAsync_ShouldThrowException_WhenSkuAlreadyExists()
    {
        // Arrange: Prepare the product being updated.
        var product = new Product
        {
            ProductId = 1,
            ProductName = "Laptop",
            SKU = "LAP001",
            CategoryId = 1,
            Category = new Category
            {
                CategoryId = 1,
                CategoryName = "Electronics"
            }
        };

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

        // Another product already uses this SKU.
        _productRepositoryMock
            .Setup(repository => repository.GetBySkuAsync("MOB001"))
            .ReturnsAsync(new Product
            {
                ProductId = 2,
                ProductName = "Mobile",
                SKU = "MOB001"
            });

        // Act: Attempt to update using the duplicate SKU.
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _productService.UpdateAsync(1, dto));

        // Assert: Verify the expected error message.
        Assert.Equal(
            "A product with this SKU already exists.",
            exception.Message);

        _productRepositoryMock.Verify(
            repository => repository.UpdateAsync(It.IsAny<Product>()),
            Times.Never);
    }

    // TEST 10: Delete an existing product successfully.
    [Fact]
    public async Task DeleteAsync_ShouldDeleteProduct_WhenProductExists()
    {
        // Arrange: Prepare an existing product.
        var product = new Product
        {
            ProductId = 1,
            ProductName = "Laptop",
            SKU = "LAP001",
            Category = new Category
            {
                CategoryId = 1,
                CategoryName = "Electronics"
            }
        };

        _productRepositoryMock
            .Setup(repository => repository.GetByIdAsync(1))
            .ReturnsAsync(product);

        _productRepositoryMock
            .Setup(repository => repository.DeleteAsync(product))
            .Returns(Task.CompletedTask);

        _productRepositoryMock
            .Setup(repository => repository.SaveChangesAsync())
            .ReturnsAsync(true);

        // Act: Delete the product.
        var result = await _productService.DeleteAsync(1);

        // Assert: Verify successful deletion.
        Assert.True(result);

        _productRepositoryMock.Verify(
            repository => repository.DeleteAsync(product),
            Times.Once);
    }

    // TEST 11: Return false when deleting a non-existing product.
    [Fact]
    public async Task DeleteAsync_ShouldReturnFalse_WhenProductDoesNotExist()
    {
        // Arrange: Simulate a product that does not exist.
        _productRepositoryMock
            .Setup(repository => repository.GetByIdAsync(100))
            .ReturnsAsync((Product?)null);

        // Act: Attempt to delete the product.
        var result = await _productService.DeleteAsync(100);

        // Assert: Verify deletion was unsuccessful.
        Assert.False(result);

        _productRepositoryMock.Verify(
            repository => repository.DeleteAsync(It.IsAny<Product>()),
            Times.Never);
    }
}
