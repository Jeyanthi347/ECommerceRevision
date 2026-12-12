
using ECommerceRevision_API.DTOs.Product;
using ECommerceRevision_API.Models;
using ECommerceRevision_API.Repositories.Interfaces;
using ECommerceRevision_API.Services.Interfaces;
using Microsoft.Extensions.Logging;

namespace ECommerceRevision_API.Services;

public class ProductService : IProductService
{
    private readonly IProductRepository _productRepository;
    private readonly ILogger<ProductService> _logger;

    public ProductService(
        IProductRepository productRepository,
        ILogger<ProductService> logger)
    {
        _productRepository = productRepository;
        _logger = logger;
    }

    // Get all products.
    public async Task<List<ProductResponseDto>> GetAllAsync()
    {
        _logger.LogInformation("Retrieving all products.");

        var products = await _productRepository.GetAllAsync();

        var result = products
            .Select(MapToResponseDto)
            .ToList();

        _logger.LogInformation(
            "Retrieved {Count} products.",
            result.Count);

        return result;
    }

    // Get a product by ID.
    public async Task<ProductResponseDto?> GetByIdAsync(int id)
    {
        _logger.LogInformation(
            "Retrieving product with ID {ProductId}.",
            id);

        var product = await _productRepository.GetByIdAsync(id);

        if (product == null)
        {
            _logger.LogWarning(
                "Product with ID {ProductId} was not found.",
                id);

            return null;
        }

        _logger.LogInformation(
            "Product with ID {ProductId} retrieved successfully.",
            id);

        return MapToResponseDto(product);
    }

    // Search, filter, sort and paginate products.
    public async Task<ProductPagedResponseDto> SearchAsync(
        ProductSearchDto searchDto)
    {
        _logger.LogInformation(
            "Searching products. CategoryId: {CategoryId}, Page: {PageNumber}, PageSize: {PageSize}.",
            searchDto.CategoryId,
            searchDto.PageNumber,
            searchDto.PageSize);

        // Validate price range.
        if (searchDto.MinPrice.HasValue &&
            searchDto.MaxPrice.HasValue &&
            searchDto.MinPrice > searchDto.MaxPrice)
        {
            _logger.LogWarning(
                "Product search rejected because minimum price exceeds maximum price.");

            throw new ArgumentException(
                "Minimum price cannot be greater than maximum price.");
        }

        // Validate category.
        if (searchDto.CategoryId.HasValue &&
            searchDto.CategoryId.Value <= 0)
        {
            _logger.LogWarning(
                "Product search rejected because category ID {CategoryId} is invalid.",
                searchDto.CategoryId);

            throw new ArgumentException(
                "Category ID must be greater than zero.");
        }

        // Get products and total matching records.
        var result = await _productRepository.SearchAsync(searchDto);

        int pageNumber = Math.Max(1, searchDto.PageNumber);
        int pageSize = Math.Clamp(searchDto.PageSize, 1, 100);

        int totalPages = (int)Math.Ceiling(
            result.TotalRecords / (double)pageSize);

        var response = new ProductPagedResponseDto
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

        _logger.LogInformation(
            "Product search completed. Total records: {TotalRecords}, Total pages: {TotalPages}.",
            response.TotalRecords,
            response.TotalPages);

        return response;
    }

    // Create a product and its Inventory record.
    public async Task<ProductResponseDto> CreateAsync(
        CreateProductDto dto)
    {
        _logger.LogInformation(
            "Creating product with SKU {SKU}.",
            dto.SKU);

        // Check whether the category exists.
        bool categoryExists =
            await _productRepository.CategoryExistsAsync(dto.CategoryId);

        if (!categoryExists)
        {
            _logger.LogWarning(
                "Product creation rejected. Category {CategoryId} does not exist.",
                dto.CategoryId);

            throw new InvalidOperationException(
                "The selected category does not exist.");
        }

        // Check duplicate SKU.
        var existingProduct =
            await _productRepository.GetBySkuAsync(dto.SKU);

        if (existingProduct != null)
        {
            _logger.LogWarning(
                "Product creation rejected because SKU {SKU} already exists.",
                dto.SKU);

            throw new InvalidOperationException(
                "A product with this SKU already exists.");
        }

        // Create Product.
        var product = new Product
        {
            ProductName = dto.ProductName.Trim(),
            Description = dto.Description,
            SKU = dto.SKU.Trim(),
            Price = dto.Price,

            // Keep existing stock property synchronized.
            StockQuantity = dto.StockQuantity,

            CategoryId = dto.CategoryId,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,

            // Automatically create Inventory.
            Inventory = new Inventory
            {
                AvailableStock = dto.StockQuantity,
                ReorderLevel = 5,
                LastUpdated = DateTime.UtcNow
            }
        };

        // Save Product and Inventory together.
        await _productRepository.AddAsync(product);
        await _productRepository.SaveChangesAsync();

        var createdProduct =
            await _productRepository.GetByIdAsync(product.ProductId);

        _logger.LogInformation(
            "Product created successfully with ID {ProductId}.",
            product.ProductId);

        return MapToResponseDto(createdProduct!);
    }

    // Update a product and synchronize Inventory.
    public async Task<ProductResponseDto?> UpdateAsync(
        int id,
        UpdateProductDto dto)
    {
        _logger.LogInformation(
            "Updating product with ID {ProductId}.",
            id);

        var product = await _productRepository.GetByIdAsync(id);

        if (product == null)
        {
            _logger.LogWarning(
                "Cannot update product. Product ID {ProductId} was not found.",
                id);

            return null;
        }

        // Check whether the category exists.
        bool categoryExists =
            await _productRepository.CategoryExistsAsync(dto.CategoryId);

        if (!categoryExists)
        {
            _logger.LogWarning(
                "Product update rejected. Category {CategoryId} does not exist.",
                dto.CategoryId);

            throw new InvalidOperationException(
                "The selected category does not exist.");
        }

        // Check duplicate SKU.
        var existingProduct =
            await _productRepository.GetBySkuAsync(dto.SKU);

        if (existingProduct != null &&
            existingProduct.ProductId != id)
        {
            _logger.LogWarning(
                "Product update rejected because SKU {SKU} belongs to another product.",
                dto.SKU);

            throw new InvalidOperationException(
                "A product with this SKU already exists.");
        }

        // Update Product properties.
        product.ProductName = dto.ProductName.Trim();
        product.Description = dto.Description;
        product.SKU = dto.SKU.Trim();
        product.Price = dto.Price;
        product.StockQuantity = dto.StockQuantity;
        product.CategoryId = dto.CategoryId;
        product.IsActive = dto.IsActive;

        // Ensure an Inventory record exists.
        if (product.Inventory == null)
        {
            product.Inventory = new Inventory
            {
                ProductId = product.ProductId,
                ReorderLevel = 5
            };
        }

        // Synchronize Inventory stock.
        product.Inventory.AvailableStock = dto.StockQuantity;
        product.Inventory.LastUpdated = DateTime.UtcNow;

        await _productRepository.UpdateAsync(product);
        await _productRepository.SaveChangesAsync();

        _logger.LogInformation(
            "Product {ProductId} updated successfully.",
            id);

        return MapToResponseDto(product);
    }

    // Delete a product.
    public async Task<bool> DeleteAsync(int id)
    {
        _logger.LogInformation(
            "Deleting product with ID {ProductId}.",
            id);

        var product = await _productRepository.GetByIdAsync(id);

        if (product == null)
        {
            _logger.LogWarning(
                "Cannot delete product. Product ID {ProductId} was not found.",
                id);

            return false;
        }

        await _productRepository.DeleteAsync(product);

        bool isDeleted =
            await _productRepository.SaveChangesAsync();

        if (isDeleted)
        {
            _logger.LogInformation(
                "Product {ProductId} deleted successfully.",
                id);
        }
        else
        {
            _logger.LogWarning(
                "Product {ProductId} could not be deleted.",
                id);
        }

        return isDeleted;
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
