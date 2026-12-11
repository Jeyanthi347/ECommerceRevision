
using ECommerceRevision_API.DTOs.Inventory;

namespace ECommerceRevision_API.Services.Interfaces;

public interface IInventoryService
{
    // Retrieve all inventory records.
    Task<List<InventoryResponseDto>> GetAllAsync();

    // Retrieve inventory using Inventory ID.
    Task<InventoryResponseDto?> GetByIdAsync(int inventoryId);

    // Retrieve low-stock products.
    Task<List<InventoryResponseDto>> GetLowStockAsync();

    // Retrieve out-of-stock products.
    Task<List<InventoryResponseDto>> GetOutOfStockAsync();

    // Adjust product stock by a positive or negative quantity.
    Task<InventoryResponseDto?> AdjustStockAsync(
        int productId,
        int quantity,
        string? reason);
}
