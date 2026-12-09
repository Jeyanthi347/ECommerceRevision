
using ECommerceRevision_API.Data;
using ECommerceRevision_API.DTOs.Product;
using ECommerceRevision_API.Models;
using ECommerceRevision_API.Repositories;
using Microsoft.EntityFrameworkCore;

namespace ECommerceRevision_Tests.RepositoryTests;

public class ProductRepositoryTests : IDisposable
{
    private readonly ApplicationDbContext _context;
    private readonly ProductRepository _productRepository;

    // Create a fresh InMemory database for every test.
    public ProductRepositoryTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _context = new ApplicationDbContext(options);

        _productRepository = new ProductRepository(_context);

        // Seed sample categories.
        var electronics = new Category
        {
            CategoryId = 1,
            CategoryName = "Electronics"
        };

        var clothing = new Category
        {
            CategoryId = 2,
            CategoryName = "Clothing"
        };

        _context.Categories.AddRange(electronics, clothing);

        // Seed sample products.
        _context.Products.AddRange(
            new Product
            {
                ProductId = 1,
                ProductName = "Laptop",
                SKU = "LAP001",
                Price = 50000,
                StockQuantity = 10,
                CategoryId = 1,
                Category = electronics,
                IsActive = true
            },
            new Product
            {
                ProductId = 2,
                ProductName = "Mobile",
                SKU = "MOB001",
                Price = 20000,
                StockQuantity = 15,
                CategoryId = 1,
                Category = electronics,
                IsActive = true
            },
            new Product
            {
                ProductId = 3,
                ProductName = "TShirt",
                SKU = "TSH001",
                Price = 1000,
                StockQuantity = 25,
                CategoryId = 2,
                Category = clothing,
                IsActive = true
            },
            new Product
            {
                ProductId = 4,
                ProductName = "Inactive Laptop",
                SKU = "LAP002",
                Price = 60000,
                StockQuantity = 5,
                CategoryId = 1,
                Category = electronics,
                IsActive = false
            }
        );

        _context.SaveChanges();
    }

    // TEST 1: Search products by product name.
    [Fact]
    public async Task SearchAsync_ShouldReturnProductsMatchingName()
    {
        var searchDto = new ProductSearchDto
        {
            SearchTerm = "Laptop"
        };

        var result = await _productRepository.SearchAsync(searchDto);

        Assert.Single(result.Products);
        Assert.Equal("Laptop", result.Products[0].ProductName);
        Assert.Equal(1, result.TotalRecords);
    }

    // TEST 2: Search products by SKU.
    [Fact]
    public async Task SearchAsync_ShouldReturnProductsMatchingSku()
    {
        var searchDto = new ProductSearchDto
        {
            SearchTerm = "MOB001"
        };

        var result = await _productRepository.SearchAsync(searchDto);

        Assert.Single(result.Products);
        Assert.Equal("Mobile", result.Products[0].ProductName);
        Assert.Equal("MOB001", result.Products[0].SKU);
    }

    // TEST 3: Filter products by category.
    [Fact]
    public async Task SearchAsync_ShouldFilterProductsByCategory()
    {
        var searchDto = new ProductSearchDto
        {
            CategoryId = 1
        };

        var result = await _productRepository.SearchAsync(searchDto);

        Assert.Equal(2, result.Products.Count);
        Assert.All(
            result.Products,
            product => Assert.Equal(1, product.CategoryId));

        Assert.Equal(2, result.TotalRecords);
    }

    // TEST 4: Filter products by minimum price.
    [Fact]
    public async Task SearchAsync_ShouldFilterProductsByMinimumPrice()
    {
        var searchDto = new ProductSearchDto
        {
            MinPrice = 20000
        };

        var result = await _productRepository.SearchAsync(searchDto);

        Assert.Equal(2, result.Products.Count);
        Assert.All(
            result.Products,
            product => Assert.True(product.Price >= 20000));
    }

    // TEST 5: Filter products by maximum price.
    [Fact]
    public async Task SearchAsync_ShouldFilterProductsByMaximumPrice()
    {
        var searchDto = new ProductSearchDto
        {
            MaxPrice = 20000
        };

        var result = await _productRepository.SearchAsync(searchDto);

        Assert.Equal(2, result.Products.Count);
        Assert.All(
            result.Products,
            product => Assert.True(product.Price <= 20000));
    }

    // TEST 6: Sort products by price in ascending order.
    [Fact]
    public async Task SearchAsync_ShouldSortProductsByPriceAscending()
    {
        var searchDto = new ProductSearchDto
        {
            SortBy = "price",
            SortOrder = "asc"
        };

        var result = await _productRepository.SearchAsync(searchDto);

        Assert.Equal(
            new decimal[] { 1000, 20000, 50000 },
            result.Products.Select(product => product.Price));
    }

    // TEST 7: Sort products by price in descending order.
    [Fact]
    public async Task SearchAsync_ShouldSortProductsByPriceDescending()
    {
        var searchDto = new ProductSearchDto
        {
            SortBy = "price",
            SortOrder = "desc"
        };

        var result = await _productRepository.SearchAsync(searchDto);

        Assert.Equal(
            new decimal[] { 50000, 20000, 1000 },
            result.Products.Select(product => product.Price));
    }

    // TEST 8: Sort products by name in ascending order.
    [Fact]
    public async Task SearchAsync_ShouldSortProductsByNameAscending()
    {
        var searchDto = new ProductSearchDto
        {
            SortBy = "name",
            SortOrder = "asc"
        };

        var result = await _productRepository.SearchAsync(searchDto);

        Assert.Equal(
            new[] { "Laptop", "Mobile", "TShirt" },
            result.Products.Select(product => product.ProductName));
    }

    // TEST 9: Sort products by name in descending order.
    [Fact]
    public async Task SearchAsync_ShouldSortProductsByNameDescending()
    {
        var searchDto = new ProductSearchDto
        {
            SortBy = "name",
            SortOrder = "desc"
        };

        var result = await _productRepository.SearchAsync(searchDto);

        Assert.Equal(
            new[] { "TShirt", "Mobile", "Laptop" },
            result.Products.Select(product => product.ProductName));
    }

    // TEST 10: Return the requested page of products.
    [Fact]
    public async Task SearchAsync_ShouldReturnRequestedPage()
    {
        var searchDto = new ProductSearchDto
        {
            PageNumber = 2,
            PageSize = 1
        };

        var result = await _productRepository.SearchAsync(searchDto);

        Assert.Single(result.Products);
        Assert.Equal(2, result.Products[0].ProductId);
        Assert.Equal(3, result.TotalRecords);
    }

    // TEST 11: Exclude inactive products from search results.
    [Fact]
    public async Task SearchAsync_ShouldExcludeInactiveProducts()
    {
        var searchDto = new ProductSearchDto
        {
            SearchTerm = "Laptop"
        };

        var result = await _productRepository.SearchAsync(searchDto);

        Assert.DoesNotContain(
            result.Products,
            product => product.ProductId == 4);

        Assert.Equal(1, result.TotalRecords);
    }

    // TEST 12: Return the related category with each product.
    [Fact]
    public async Task SearchAsync_ShouldIncludeProductCategory()
    {
        var searchDto = new ProductSearchDto
        {
            SearchTerm = "Laptop"
        };

        var result = await _productRepository.SearchAsync(searchDto);

        Assert.Single(result.Products);
        Assert.NotNull(result.Products[0].Category);
        Assert.Equal(
            "Electronics",
            result.Products[0].Category.CategoryName);
    }

    // Dispose the database after each test.
    public void Dispose()
    {
        _context.Dispose();
    }
}

