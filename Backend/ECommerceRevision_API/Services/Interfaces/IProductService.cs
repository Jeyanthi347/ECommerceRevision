
using ECommerceRevision_API.DTOs.Product;

namespace ECommerceRevision_API.Services.Interfaces;

public interface IProductService
{
    // Get all products.
    Task<List<ProductResponseDto>> GetAllAsync();

    // Get a product by ID.
    Task<ProductResponseDto?> GetByIdAsync(int id);

    // Search, filter, sort and paginate products.
    Task<ProductPagedResponseDto> SearchAsync(
        ProductSearchDto searchDto);

    // Create a product.
    Task<ProductResponseDto> CreateAsync(CreateProductDto dto);

    // Update a product.
    Task<ProductResponseDto?> UpdateAsync(
        int id,
        UpdateProductDto dto);

    // Delete a product.
    Task<bool> DeleteAsync(int id);
}
