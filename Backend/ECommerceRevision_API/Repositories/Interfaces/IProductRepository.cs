
using ECommerceRevision_API.DTOs.Product;
using ECommerceRevision_API.Models;

namespace ECommerceRevision_API.Repositories.Interfaces;

public interface IProductRepository
{
    // Get all products.
    Task<List<Product>> GetAllAsync();

    // Get a product by ID.
    Task<Product?> GetByIdAsync(int id);

    // Get a product by SKU.
    Task<Product?> GetBySkuAsync(string sku);

    // Check whether a category exists.
    Task<bool> CategoryExistsAsync(int categoryId);

    // Search, filter, sort and paginate products.
    Task<(List<Product> Products, int TotalRecords)> SearchAsync(
        ProductSearchDto searchDto);

    // Add a new product.
    Task AddAsync(Product product);

    // Update an existing product.
    Task UpdateAsync(Product product);

    // Delete a product.
    Task DeleteAsync(Product product);

    // Save database changes.
    Task<bool> SaveChangesAsync();
}
