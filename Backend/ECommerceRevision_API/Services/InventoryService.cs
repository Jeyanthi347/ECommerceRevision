
using ECommerceRevision_API.DTOs.Inventory;
using ECommerceRevision_API.Models;
using ECommerceRevision_API.Repositories.Interfaces;
using ECommerceRevision_API.Services.Interfaces;

namespace ECommerceRevision_API.Services;

public class InventoryService : IInventoryService
{
    private readonly IInventoryRepository _inventoryRepository;

    public InventoryService(IInventoryRepository inventoryRepository)
    {
        _inventoryRepository = inventoryRepository;
    }

    // Retrieve all inventory records.
    public async Task<List<InventoryResponseDto>> GetAllAsync()
    {
        var inventories = await _inventoryRepository.GetAllAsync();

        return inventories
            .Select(MapToResponseDto)
            .ToList();
    }

    // Retrieve inventory using Inventory ID.
    public async Task<InventoryResponseDto?> GetByIdAsync(int inventoryId)
    {
        if (inventoryId <= 0)
        {
            throw new ArgumentException(
                "Inventory ID must be greater than zero.");
        }

        var inventory = await _inventoryRepository.GetByIdAsync(inventoryId);

        return inventory == null
            ? null
            : MapToResponseDto(inventory);
    }

    // Retrieve low-stock products.
    public async Task<List<InventoryResponseDto>> GetLowStockAsync()
    {
        var inventories = await _inventoryRepository.GetLowStockAsync();

        return inventories
            .Select(MapToResponseDto)
            .ToList();
    }

    // Retrieve out-of-stock products.
    public async Task<List<InventoryResponseDto>> GetOutOfStockAsync()
    {
        var inventories = await _inventoryRepository.GetOutOfStockAsync();

        return inventories
            .Select(MapToResponseDto)
            .ToList();
    }

    // Adjust product stock using a positive or negative quantity.
    public async Task<InventoryResponseDto?> AdjustStockAsync(
        int productId,
        int quantity,
        string? reason)
    {
        if (productId <= 0)
        {
            throw new ArgumentException(
                "Product ID must be greater than zero.");
        }

        if (quantity == 0)
        {
            throw new ArgumentException(
                "Stock adjustment quantity cannot be zero.");
        }

        var inventory =
            await _inventoryRepository.GetByProductIdAsync(productId);

        if (inventory == null)
        {
            return null;
        }

        // Calculate the new stock using long to detect integer overflow.
        long updatedStock =
            (long)inventory.AvailableStock + quantity;

        // Prevent negative stock and integer overflow.
        if (updatedStock < 0)
        {
            throw new InvalidOperationException(
                "Insufficient stock. Available stock cannot become negative.");
        }

        if (updatedStock > int.MaxValue)
        {
            throw new InvalidOperationException(
                "Stock adjustment exceeds the maximum supported quantity.");
        }

        // Synchronize Inventory and Product stock.
        inventory.AvailableStock = (int)updatedStock;
        inventory.Product.StockQuantity = (int)updatedStock;

        // Update the last modified timestamp.
        inventory.LastUpdated = DateTime.UtcNow;

        await _inventoryRepository.SaveChangesAsync();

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
