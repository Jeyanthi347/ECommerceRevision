
using ECommerceRevision_API.Models;

namespace ECommerceRevision_API.Repositories.Interfaces;

public interface IInventoryRepository
{
    // Retrieve all inventory records with their products.
    Task<List<Inventory>> GetAllAsync();

    // Retrieve inventory by its ID.
    Task<Inventory?> GetByIdAsync(int inventoryId);

    // Retrieve inventory using Product ID.
    Task<Inventory?> GetByProductIdAsync(int productId);

    // Retrieve products whose stock is at or below reorder level.
    Task<List<Inventory>> GetLowStockAsync();

    // Retrieve products that have no available stock.
    Task<List<Inventory>> GetOutOfStockAsync();

    // Add a new inventory record.
    Task AddAsync(Inventory inventory);

    // Save inventory changes.
    Task SaveChangesAsync();
}
