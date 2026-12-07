
using ECommerceRevision_API.DTOs.Product;
using ECommerceRevision_API.Models;
using ECommerceRevision_API.Repositories.Interfaces;
using ECommerceRevision_API.Services.Interfaces;

namespace ECommerceRevision_API.Services;

public class ProductService : IProductService
{
    private readonly IProductRepository _productRepository;

    public ProductService(IProductRepository productRepository)
    {
        _productRepository = productRepository;
    }

    public async Task<List<ProductResponseDto>> GetAllAsync()
    {
        var products = await _productRepository.GetAllAsync();

        return products.Select(MapToResponseDto).ToList();
    }

    public async Task<ProductResponseDto?> GetByIdAsync(int id)
    {
        var product = await _productRepository.GetByIdAsync(id);

        if (product == null)
            return null;

        return MapToResponseDto(product);
    }

    public async Task<ProductResponseDto> CreateAsync(
        CreateProductDto dto)
    {
        bool categoryExists =
            await _productRepository.CategoryExistsAsync(dto.CategoryId);

        if (!categoryExists)
            throw new InvalidOperationException(
                "The selected category does not exist.");

        var existingProduct =
            await _productRepository.GetBySkuAsync(dto.SKU);

        if (existingProduct != null)
            throw new InvalidOperationException(
                "A product with this SKU already exists.");

        var product = new Product
        {
            ProductName = dto.ProductName.Trim(),
            Description = dto.Description,
            SKU = dto.SKU.Trim(),
            Price = dto.Price,
            StockQuantity = dto.StockQuantity,
            CategoryId = dto.CategoryId,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        await _productRepository.AddAsync(product);
        await _productRepository.SaveChangesAsync();

        var createdProduct =
            await _productRepository.GetByIdAsync(product.ProductId);

        return MapToResponseDto(createdProduct!);
    }

    public async Task<ProductResponseDto?> UpdateAsync(
        int id,
        UpdateProductDto dto)
    {
        var product = await _productRepository.GetByIdAsync(id);

        if (product == null)
            return null;

        bool categoryExists =
            await _productRepository.CategoryExistsAsync(dto.CategoryId);

        if (!categoryExists)
            throw new InvalidOperationException(
                "The selected category does not exist.");

        var existingProduct =
            await _productRepository.GetBySkuAsync(dto.SKU);

        if (existingProduct != null &&
            existingProduct.ProductId != id)
        {
            throw new InvalidOperationException(
                "A product with this SKU already exists.");
        }

        product.ProductName = dto.ProductName.Trim();
        product.Description = dto.Description;
        product.SKU = dto.SKU.Trim();
        product.Price = dto.Price;
        product.StockQuantity = dto.StockQuantity;
        product.CategoryId = dto.CategoryId;
        product.IsActive = dto.IsActive;

        await _productRepository.UpdateAsync(product);
        await _productRepository.SaveChangesAsync();

        return MapToResponseDto(product);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var product = await _productRepository.GetByIdAsync(id);

        if (product == null)
            return false;

        await _productRepository.DeleteAsync(product);

        return await _productRepository.SaveChangesAsync();
    }

    private static ProductResponseDto MapToResponseDto(Product product)
    {
        return new ProductResponseDto
        {
            ProductId = product.ProductId,
            ProductName = product.ProductName,
            Description = product.Description,
            SKU = product.SKU,
            Price = product.Price,
            StockQuantity = product.StockQuantity,
            CategoryId = product.CategoryId,
            CategoryName = product.Category.CategoryName,
            IsActive = product.IsActive,
            CreatedAt = product.CreatedAt
        };
    }
}
