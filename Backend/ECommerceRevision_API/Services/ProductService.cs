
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

    // Get all products.
    public async Task<List<ProductResponseDto>> GetAllAsync()
    {
        var products = await _productRepository.GetAllAsync();

        return products.Select(MapToResponseDto).ToList();
    }

    // Get a product by ID.
    public async Task<ProductResponseDto?> GetByIdAsync(int id)
    {
        var product = await _productRepository.GetByIdAsync(id);

        if (product == null)
            return null;

        return MapToResponseDto(product);
    }

    // Search, filter, sort and paginate products.
    public async Task<ProductPagedResponseDto> SearchAsync(
        ProductSearchDto searchDto)
    {
        // Validate price range.
        if (searchDto.MinPrice.HasValue &&
            searchDto.MaxPrice.HasValue &&
            searchDto.MinPrice > searchDto.MaxPrice)
        {
            throw new ArgumentException(
                "Minimum price cannot be greater than maximum price.");
        }

        // Validate category.
        if (searchDto.CategoryId.HasValue &&
            searchDto.CategoryId.Value <= 0)
        {
            throw new ArgumentException(
                "Category ID must be greater than zero.");
        }

        // Get products and total matching records.
        var result = await _productRepository.SearchAsync(searchDto);

        int pageNumber = Math.Max(1, searchDto.PageNumber);
        int pageSize = Math.Clamp(searchDto.PageSize, 1, 100);

        int totalPages = (int)Math.Ceiling(
            result.TotalRecords / (double)pageSize);

        return new ProductPagedResponseDto
        {
            Products = result.Products
                .Select(MapToResponseDto)
                .ToList(),

            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalRecords = result.TotalRecords,
            TotalPages = totalPages,
            HasPreviousPage = pageNumber > 1,
            HasNextPage = pageNumber < totalPages
        };
    }

    // Create a product.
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

    // Update a product.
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

    // Delete a product.
    public async Task<bool> DeleteAsync(int id)
    {
        var product = await _productRepository.GetByIdAsync(id);

        if (product == null)
            return false;

        await _productRepository.DeleteAsync(product);

        return await _productRepository.SaveChangesAsync();
    }

    // Convert Product entity into response DTO.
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
