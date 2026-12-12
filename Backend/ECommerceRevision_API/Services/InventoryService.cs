using ECommerceRevision_API.DTOs.Inventory;
using ECommerceRevision_API.Models;
using ECommerceRevision_API.Repositories.Interfaces;
using ECommerceRevision_API.Services.Interfaces;
using Microsoft.Extensions.Logging;

namespace ECommerceRevision_API.Services;

public class InventoryService : IInventoryService
{
    private readonly IInventoryRepository _inventoryRepository;
    private readonly ILogger<InventoryService> _logger;

    public InventoryService(
        IInventoryRepository inventoryRepository,
        ILogger<InventoryService> logger)
    {
        _inventoryRepository = inventoryRepository;
        _logger = logger;
    }

    // Retrieve all inventory records.
    public async Task<List<InventoryResponseDto>> GetAllAsync()
    {
        _logger.LogInformation(
            "Retrieving all inventory records.");

        var inventories = await _inventoryRepository.GetAllAsync();

        var result = inventories
            .Select(MapToResponseDto)
            .ToList();

        _logger.LogInformation(
            "Retrieved {Count} inventory records.",
            result.Count);

        return result;
    }

    // Retrieve inventory using Inventory ID.
    public async Task<InventoryResponseDto?> GetByIdAsync(int inventoryId)
    {
        if (inventoryId <= 0)
        {
            _logger.LogWarning(
                "Invalid inventory ID {InventoryId} supplied.",
                inventoryId);

            throw new ArgumentException(
                "Inventory ID must be greater than zero.");
        }

        _logger.LogInformation(
            "Retrieving inventory record {InventoryId}.",
            inventoryId);

        var inventory =
            await _inventoryRepository.GetByIdAsync(inventoryId);

        if (inventory == null)
        {
            _logger.LogWarning(
                "Inventory record {InventoryId} was not found.",
                inventoryId);

            return null;
        }

        _logger.LogInformation(
            "Inventory record {InventoryId} retrieved successfully.",
            inventoryId);

        return MapToResponseDto(inventory);
    }

    // Retrieve low-stock products.
    public async Task<List<InventoryResponseDto>> GetLowStockAsync()
    {
        _logger.LogInformation(
            "Retrieving low-stock inventory records.");

        var inventories =
            await _inventoryRepository.GetLowStockAsync();

        var result = inventories
            .Select(MapToResponseDto)
            .ToList();

        _logger.LogInformation(
            "Retrieved {Count} low-stock inventory records.",
            result.Count);

        return result;
    }

    // Retrieve out-of-stock products.
    public async Task<List<InventoryResponseDto>> GetOutOfStockAsync()
    {
        _logger.LogInformation(
            "Retrieving out-of-stock inventory records.");

        var inventories =
            await _inventoryRepository.GetOutOfStockAsync();

        var result = inventories
            .Select(MapToResponseDto)
            .ToList();

        _logger.LogInformation(
            "Retrieved {Count} out-of-stock inventory records.",
            result.Count);

        return result;
    }

    // Adjust product stock using a positive or negative quantity.
    public async Task<InventoryResponseDto?> AdjustStockAsync(
        int productId,
        int quantity,
        string? reason)
    {
        if (productId <= 0)
        {
            _logger.LogWarning(
                "Invalid product ID {ProductId} supplied for stock adjustment.",
                productId);

            throw new ArgumentException(
                "Product ID must be greater than zero.");
        }

        if (quantity == 0)
        {
            _logger.LogWarning(
                "Zero quantity supplied for stock adjustment of product {ProductId}.",
                productId);

            throw new ArgumentException(
                "Stock adjustment quantity cannot be zero.");
        }

        _logger.LogInformation(
            "Adjusting stock for product {ProductId} by {Quantity}.",
            productId,
            quantity);

        var inventory =
            await _inventoryRepository.GetByProductIdAsync(productId);

        if (inventory == null)
        {
            _logger.LogWarning(
                "Cannot adjust stock. Inventory for product {ProductId} was not found.",
                productId);

            return null;
        }

        // Calculate the new stock using long to detect integer overflow.
        long updatedStock =
            (long)inventory.AvailableStock + quantity;

        // Prevent negative stock and integer overflow.
        if (updatedStock < 0)
        {
            _logger.LogWarning(
                "Stock adjustment rejected for product {ProductId}. Available stock: {AvailableStock}, requested adjustment: {Quantity}.",
                productId,
                inventory.AvailableStock,
                quantity);

            throw new InvalidOperationException(
                "Insufficient stock. Available stock cannot become negative.");
        }

        if (updatedStock > int.MaxValue)
        {
            _logger.LogWarning(
                "Stock adjustment rejected for product {ProductId} because the maximum supported quantity would be exceeded.",
                productId);

            throw new InvalidOperationException(
                "Stock adjustment exceeds the maximum supported quantity.");
        }

        // Synchronize Inventory and Product stock.
        inventory.AvailableStock = (int)updatedStock;
        inventory.Product.StockQuantity = (int)updatedStock;

        // Update the last modified timestamp.
        inventory.LastUpdated = DateTime.UtcNow;

        await _inventoryRepository.SaveChangesAsync();

        _logger.LogInformation(
            "Stock adjusted successfully for product {ProductId}. New available stock: {AvailableStock}.",
            productId,
            inventory.AvailableStock);

        return MapToResponseDto(inventory);
    }

    // Convert Inventory entity into response DTO.
    private static InventoryResponseDto MapToResponseDto(
        Inventory inventory)
    {
        return new InventoryResponseDto
        {
            InventoryId = inventory.InventoryId,
            ProductId = inventory.ProductId,
            ProductName = inventory.Product.ProductName,
            SKU = inventory.Product.SKU,
            AvailableStock = inventory.AvailableStock,
            ReorderLevel = inventory.ReorderLevel,
            LastUpdated = inventory.LastUpdated,

            IsLowStock =
                inventory.AvailableStock > 0 &&
                inventory.AvailableStock <= inventory.ReorderLevel,

            IsOutOfStock = inventory.AvailableStock == 0
        };
    }
}