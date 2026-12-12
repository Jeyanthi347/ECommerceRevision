
using ECommerceRevision_API.DTOs.Category;
using ECommerceRevision_API.Models;
using ECommerceRevision_API.Repositories.Interfaces;
using ECommerceRevision_API.Services;

using Microsoft.Extensions.Logging.Abstractions;

using Moq;

namespace ECommerceRevision_Tests.ServiceTests;

public class CategoryServiceTests
{
    private readonly Mock<ICategoryRepository> _categoryRepositoryMock;
    private readonly CategoryService _categoryService;

    // Create a fresh mock and service instance for every test.
    public CategoryServiceTests()
    {
        _categoryRepositoryMock = new Mock<ICategoryRepository>();

        _categoryService = new CategoryService(
            _categoryRepositoryMock.Object,
            NullLogger<CategoryService>.Instance);
    }

    // TEST 1: Get all categories.
    [Fact]
    public async Task GetAllAsync_ShouldReturnAllCategories()
    {
        // Arrange
        var categories = new List<Category>
        {
            new()
            {
                CategoryId = 1,
                CategoryName = "Electronics"
            },
            new()
            {
                CategoryId = 2,
                CategoryName = "Clothing"
            }
        };

        _categoryRepositoryMock
            .Setup(repository => repository.GetAllAsync())
            .ReturnsAsync(categories);

        // Act
        var result = await _categoryService.GetAllAsync();

        // Assert
        Assert.Equal(2, result.Count);
        Assert.Equal("Electronics", result[0].CategoryName);
        Assert.Equal("Clothing", result[1].CategoryName);
    }

    // TEST 2: Return an empty list when no categories exist.
    [Fact]
    public async Task GetAllAsync_ShouldReturnEmptyList_WhenNoCategoriesExist()
    {
        // Arrange
        _categoryRepositoryMock
            .Setup(repository => repository.GetAllAsync())
            .ReturnsAsync(new List<Category>());

        // Act
        var result = await _categoryService.GetAllAsync();

        // Assert
        Assert.Empty(result);
    }

    // TEST 3: Get a category when it exists.
    [Fact]
    public async Task GetByIdAsync_ShouldReturnCategory_WhenCategoryExists()
    {
        // Arrange
        var category = new Category
        {
            CategoryId = 1,
            CategoryName = "Electronics"
        };

        _categoryRepositoryMock
            .Setup(repository => repository.GetByIdAsync(1))
            .ReturnsAsync(category);

        // Act
        var result = await _categoryService.GetByIdAsync(1);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(1, result.CategoryId);
        Assert.Equal("Electronics", result.CategoryName);
    }

    // TEST 4: Return null when the category does not exist.
    [Fact]
    public async Task GetByIdAsync_ShouldReturnNull_WhenCategoryDoesNotExist()
    {
        // Arrange
        _categoryRepositoryMock
            .Setup(repository => repository.GetByIdAsync(100))
            .ReturnsAsync((Category?)null);

        // Act
        var result = await _categoryService.GetByIdAsync(100);

        // Assert
        Assert.Null(result);
    }

    // TEST 5: Create a category with a unique name.
    [Fact]
    public async Task CreateAsync_ShouldCreateCategory_WhenNameIsUnique()
    {
        // Arrange
        var dto = new CreateCategoryDto
        {
            CategoryName = "Electronics",
            Description = "Electronic products"
        };

        _categoryRepositoryMock
            .Setup(repository => repository.GetByNameAsync("Electronics"))
            .ReturnsAsync((Category?)null);

        _categoryRepositoryMock
            .Setup(repository => repository.AddAsync(It.IsAny<Category>()))
            .Callback<Category>(category => category.CategoryId = 1)
            .Returns(Task.CompletedTask);

        _categoryRepositoryMock
            .Setup(repository => repository.SaveChangesAsync())
            .ReturnsAsync(true);

        // Act
        var result = await _categoryService.CreateAsync(dto);

        // Assert
        Assert.Equal(1, result.CategoryId);
        Assert.Equal("Electronics", result.CategoryName);

        _categoryRepositoryMock.Verify(
            repository => repository.AddAsync(It.IsAny<Category>()),
            Times.Once);
    }

    // TEST 6: Reject creation when the category name already exists.
    [Fact]
    public async Task CreateAsync_ShouldThrowException_WhenNameAlreadyExists()
    {
        // Arrange
        var dto = new CreateCategoryDto
        {
            CategoryName = "Electronics"
        };

        _categoryRepositoryMock
            .Setup(repository => repository.GetByNameAsync("Electronics"))
            .ReturnsAsync(new Category
            {
                CategoryId = 1,
                CategoryName = "Electronics"
            });

        // Act
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _categoryService.CreateAsync(dto));

        // Assert
        Assert.Equal(
            "A category with this name already exists.",
            exception.Message);

        _categoryRepositoryMock.Verify(
            repository => repository.AddAsync(It.IsAny<Category>()),
            Times.Never);
    }

    // TEST 7: Update an existing category successfully.
    [Fact]
    public async Task UpdateAsync_ShouldUpdateCategory_WhenCategoryExists()
    {
        // Arrange
        var category = new Category
        {
            CategoryId = 1,
            CategoryName = "Electronics"
        };

        var dto = new UpdateCategoryDto
        {
            CategoryName = "Electronic Devices",
            Description = "Updated description"
        };

        _categoryRepositoryMock
            .Setup(repository => repository.GetByIdAsync(1))
            .ReturnsAsync(category);

        _categoryRepositoryMock
            .Setup(repository => repository.GetByNameAsync("Electronic Devices"))
            .ReturnsAsync((Category?)null);

        _categoryRepositoryMock
            .Setup(repository => repository.UpdateAsync(It.IsAny<Category>()))
            .Returns(Task.CompletedTask);

        _categoryRepositoryMock
            .Setup(repository => repository.SaveChangesAsync())
            .ReturnsAsync(true);

        // Act
        var result = await _categoryService.UpdateAsync(1, dto);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("Electronic Devices", result.CategoryName);
        Assert.Equal("Updated description", result.Description);

        _categoryRepositoryMock.Verify(
            repository => repository.UpdateAsync(category),
            Times.Once);
    }

    // TEST 8: Return null when updating a non-existing category.
    [Fact]
    public async Task UpdateAsync_ShouldReturnNull_WhenCategoryDoesNotExist()
    {
        // Arrange
        var dto = new UpdateCategoryDto
        {
            CategoryName = "Updated Category"
        };

        _categoryRepositoryMock
            .Setup(repository => repository.GetByIdAsync(100))
            .ReturnsAsync((Category?)null);

        // Act
        var result = await _categoryService.UpdateAsync(100, dto);

        // Assert
        Assert.Null(result);

        _categoryRepositoryMock.Verify(
            repository => repository.UpdateAsync(It.IsAny<Category>()),
            Times.Never);
    }

    // TEST 9: Reject update when another category has the same name.
    [Fact]
    public async Task UpdateAsync_ShouldThrowException_WhenNameAlreadyExists()
    {
        // Arrange
        var category = new Category
        {
            CategoryId = 1,
            CategoryName = "Electronics"
        };

        var dto = new UpdateCategoryDto
        {
            CategoryName = "Clothing"
        };

        _categoryRepositoryMock
            .Setup(repository => repository.GetByIdAsync(1))
            .ReturnsAsync(category);

        _categoryRepositoryMock
            .Setup(repository => repository.GetByNameAsync("Clothing"))
            .ReturnsAsync(new Category
            {
                CategoryId = 2,
                CategoryName = "Clothing"
            });

        // Act
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _categoryService.UpdateAsync(1, dto));

        // Assert
        Assert.Equal(
            "A category with this name already exists.",
            exception.Message);

        _categoryRepositoryMock.Verify(
            repository => repository.UpdateAsync(It.IsAny<Category>()),
            Times.Never);
    }

    // TEST 10: Delete a category successfully when it has no products.
    [Fact]
    public async Task DeleteAsync_ShouldDeleteCategory_WhenCategoryHasNoProducts()
    {
        // Arrange
        var category = new Category
        {
            CategoryId = 1,
            CategoryName = "Electronics"
        };

        _categoryRepositoryMock
            .Setup(repository => repository.GetByIdAsync(1))
            .ReturnsAsync(category);

        _categoryRepositoryMock
            .Setup(repository => repository.HasProductsAsync(1))
            .ReturnsAsync(false);

        _categoryRepositoryMock
            .Setup(repository => repository.DeleteAsync(category))
            .Returns(Task.CompletedTask);

        _categoryRepositoryMock
            .Setup(repository => repository.SaveChangesAsync())
            .ReturnsAsync(true);

        // Act
        var result = await _categoryService.DeleteAsync(1);

        // Assert
        Assert.True(result);

        _categoryRepositoryMock.Verify(
            repository => repository.DeleteAsync(category),
            Times.Once);
    }

    // TEST 11: Return false when deleting a non-existing category.
    [Fact]
    public async Task DeleteAsync_ShouldReturnFalse_WhenCategoryDoesNotExist()
    {
        // Arrange
        _categoryRepositoryMock
            .Setup(repository => repository.GetByIdAsync(100))
            .ReturnsAsync((Category?)null);

        // Act
        var result = await _categoryService.DeleteAsync(100);

        // Assert
        Assert.False(result);

        _categoryRepositoryMock.Verify(
            repository => repository.DeleteAsync(It.IsAny<Category>()),
            Times.Never);
    }

    // TEST 12: Reject deletion when the category contains products.
    [Fact]
    public async Task DeleteAsync_ShouldThrowException_WhenCategoryHasProducts()
    {
        // Arrange
        var category = new Category
        {
            CategoryId = 1,
            CategoryName = "Electronics"
        };

        _categoryRepositoryMock
            .Setup(repository => repository.GetByIdAsync(1))
            .ReturnsAsync(category);

        _categoryRepositoryMock
            .Setup(repository => repository.HasProductsAsync(1))
            .ReturnsAsync(true);

        // Act
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _categoryService.DeleteAsync(1));

        // Assert
        Assert.Equal(
            "Cannot delete a category that contains products.",
            exception.Message);

        _categoryRepositoryMock.Verify(
            repository => repository.DeleteAsync(It.IsAny<Category>()),
            Times.Never);
    }
}
