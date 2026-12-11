
using ECommerceRevision_API.Data;
using ECommerceRevision_API.DTOs.Product;
using ECommerceRevision_API.Models;
using ECommerceRevision_API.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ECommerceRevision_API.Repositories;

public class ProductRepository : IProductRepository
{
    private readonly ApplicationDbContext _context;

    public ProductRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    // Get all products.
    public async Task<List<Product>> GetAllAsync()
    {
        return await _context.Products
            .Include(product => product.Category)
            .AsNoTracking()
            .ToListAsync();
    }

    // Get a product by ID.
    // Include Inventory for stock synchronization.
    public async Task<Product?> GetByIdAsync(int id)
    {
        return await _context.Products
            .Include(product => product.Category)
            .Include(product => product.Inventory)
            .FirstOrDefaultAsync(
                product => product.ProductId == id);
    }

    // Get a product by SKU.
    public async Task<Product?> GetBySkuAsync(string sku)
    {
        return await _context.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(
                product => product.SKU == sku);
    }

    // Check whether a category exists.
    public async Task<bool> CategoryExistsAsync(int categoryId)
    {
        return await _context.Categories
            .AnyAsync(category => category.CategoryId == categoryId);
    }

    // Search, filter, sort and paginate active products.
    public async Task<(List<Product> Products, int TotalRecords)>
        SearchAsync(ProductSearchDto searchDto)
    {
        // Only active products should appear in customer search.
        var query = _context.Products
            .Where(product => product.IsActive)
            .Include(product => product.Category)
            .AsNoTracking()
            .AsQueryable();

        // Search by product name, SKU or description.
        if (!string.IsNullOrWhiteSpace(searchDto.SearchTerm))
        {
            string searchTerm = searchDto.SearchTerm.Trim();

            query = query.Where(product =>
                product.ProductName.Contains(searchTerm) ||
                product.SKU.Contains(searchTerm) ||
                (product.Description != null &&
                 product.Description.Contains(searchTerm)));
        }

        // Filter by category.
        if (searchDto.CategoryId.HasValue)
        {
            query = query.Where(product =>
                product.CategoryId == searchDto.CategoryId.Value);
        }

        // Filter by minimum price.
        if (searchDto.MinPrice.HasValue)
        {
            query = query.Where(product =>
                product.Price >= searchDto.MinPrice.Value);
        }

        // Filter by maximum price.
        if (searchDto.MaxPrice.HasValue)
        {
            query = query.Where(product =>
                product.Price <= searchDto.MaxPrice.Value);
        }

        // Count matching records before pagination.
        int totalRecords = await query.CountAsync();

        // Sorting.
        string sortBy = searchDto.SortBy?.ToLower() ?? "productname";
        string sortOrder = searchDto.SortOrder?.ToLower() ?? "asc";

        query = sortBy switch
        {
            "price" => sortOrder == "desc"
                ? query.OrderByDescending(product => product.Price)
                : query.OrderBy(product => product.Price),

            "createdat" => sortOrder == "desc"
                ? query.OrderByDescending(product => product.CreatedAt)
                : query.OrderBy(product => product.CreatedAt),

            "name" or "productname" => sortOrder == "desc"
                ? query.OrderByDescending(product => product.ProductName)
                : query.OrderBy(product => product.ProductName),

            _ => query.OrderBy(product => product.ProductName)
        };

        // Pagination.
        int pageNumber = Math.Max(1, searchDto.PageNumber);
        int pageSize = Math.Clamp(searchDto.PageSize, 1, 100);

        var products = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (products, totalRecords);
    }

    // Add a product.
    public async Task AddAsync(Product product)
    {
        await _context.Products.AddAsync(product);
    }

    // Update a product.
    public Task UpdateAsync(Product product)
    {
        _context.Products.Update(product);

        return Task.CompletedTask;
    }

    // Delete a product.
    public Task DeleteAsync(Product product)
    {
        _context.Products.Remove(product);

        return Task.CompletedTask;
    }

    // Save changes.
    public async Task<bool> SaveChangesAsync()
    {
        return await _context.SaveChangesAsync() > 0;
    }
}
