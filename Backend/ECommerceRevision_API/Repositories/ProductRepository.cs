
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

    public async Task<List<Product>> GetAllAsync()
    {
        return await _context.Products
            .Include(product => product.Category)
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<Product?> GetByIdAsync(int id)
    {
        return await _context.Products
            .Include(product => product.Category)
            .FirstOrDefaultAsync(product => product.ProductId == id);
    }

    public async Task<Product?> GetBySkuAsync(string sku)
    {
        return await _context.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(product => product.SKU == sku);
    }

    public async Task<bool> CategoryExistsAsync(int categoryId)
    {
        return await _context.Categories
            .AnyAsync(category => category.CategoryId == categoryId);
    }

    public async Task<(List<Product> Products, int TotalRecords)> SearchAsync(
        ProductSearchDto searchDto)
    {
        IQueryable<Product> query = _context.Products
            .Where(product => product.IsActive);

        // Search by product name or SKU.
        if (!string.IsNullOrWhiteSpace(searchDto.SearchTerm))
        {
            string searchTerm = $"%{searchDto.SearchTerm.Trim()}%";

            query = query.Where(product =>
                EF.Functions.Like(product.ProductName, searchTerm) ||
                EF.Functions.Like(product.SKU, searchTerm));
        }

        // Category filter.
        if (searchDto.CategoryId.HasValue)
        {
            query = query.Where(product =>
                product.CategoryId == searchDto.CategoryId.Value);
        }

        // Minimum price filter.
        if (searchDto.MinPrice.HasValue)
        {
            query = query.Where(product =>
                product.Price >= searchDto.MinPrice.Value);
        }

        // Maximum price filter.
        if (searchDto.MaxPrice.HasValue)
        {
            query = query.Where(product =>
                product.Price <= searchDto.MaxPrice.Value);
        }

        // Count matching products before pagination.
        int totalRecords = await query.CountAsync();

        bool descending = string.Equals(
            searchDto.SortOrder,
            "desc",
            StringComparison.OrdinalIgnoreCase);

        // Apply sorting.
        IOrderedQueryable<Product> orderedQuery =
            searchDto.SortBy?.Trim().ToLowerInvariant() switch
            {
                "name" => descending
                    ? query.OrderByDescending(product => product.ProductName)
                    : query.OrderBy(product => product.ProductName),

                "price" => descending
                    ? query.OrderByDescending(product => product.Price)
                    : query.OrderBy(product => product.Price),

                _ => query.OrderBy(product => product.ProductId)
            };

        // Secondary sorting for consistent pagination.
        orderedQuery = orderedQuery.ThenBy(
            product => product.ProductId);

        // Validate pagination.
        int pageNumber = Math.Max(1, searchDto.PageNumber);
        int pageSize = Math.Clamp(searchDto.PageSize, 1, 100);

        // Retrieve the requested page.
        var products = await orderedQuery
            .Include(product => product.Category)
            .AsNoTracking()
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (products, totalRecords);
    }

    public async Task AddAsync(Product product)
    {
        await _context.Products.AddAsync(product);
    }

    public Task UpdateAsync(Product product)
    {
        _context.Products.Update(product);
        return Task.CompletedTask;
    }

    public Task DeleteAsync(Product product)
    {
        _context.Products.Remove(product);
        return Task.CompletedTask;
    }

    public async Task<bool> SaveChangesAsync()
    {
        return await _context.SaveChangesAsync() > 0;
    }
}
