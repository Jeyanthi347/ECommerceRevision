
using ECommerceRevision_API.Data;
using ECommerceRevision_API.Models;
using ECommerceRevision_API.Services;
using Microsoft.EntityFrameworkCore;

namespace ECommerceRevision_Tests.ServiceTests;

public class CategoryServiceTests
{
    [Fact]
    public async Task GetAllCategoriesAsync_ShouldReturnAllCategories()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        using var context = new ApplicationDbContext(options);

        context.Categories.AddRange(
            new Category
            {
                CategoryName = "Electronics",
                Description = "Electronic products"
            },
            new Category
            {
                CategoryName = "Clothing",
                Description = "Clothing products"
            });

        await context.SaveChangesAsync();

        var service = new CategoryService(context);

        // Act
        var result = await service.GetAllCategoriesAsync();

        // Assert
        Assert.Equal(2, result.Count);
        Assert.Contains(result, category =>
            category.CategoryName == "Electronics");
        Assert.Contains(result, category =>
            category.CategoryName == "Clothing");
    }
}
