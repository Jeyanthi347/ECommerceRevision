
using ECommerceRevision_API.Data;
using ECommerceRevision_API.Models;
using ECommerceRevision_API.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ECommerceRevision_API.Repositories;

public class InventoryRepository : IInventoryRepository
{
    private readonly ApplicationDbContext _context;

    public InventoryRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    // Retrieve all inventory records with their products.
    public async Task<List<Inventory>> GetAllAsync()
    {
        return await _context.Inventories
            .Include(inventory => inventory.Product)
            .AsNoTracking()
            .ToListAsync();
    }

    // Retrieve inventory by Inventory ID.
    public async Task<Inventory?> GetByIdAsync(int inventoryId)
    {
        return await _context.Inventories
            .Include(inventory => inventory.Product)
            .FirstOrDefaultAsync(
                inventory => inventory.InventoryId == inventoryId);
    }

    // Retrieve inventory using Product ID.
    public async Task<Inventory?> GetByProductIdAsync(int productId)
    {
        return await _context.Inventories
            .Include(inventory => inventory.Product)
            .FirstOrDefaultAsync(
                inventory => inventory.ProductId == productId);
    }

    // Retrieve products whose stock is at or below reorder level.
    public async Task<List<Inventory>> GetLowStockAsync()
    {
        return await _context.Inventories
            .Include(inventory => inventory.Product)
            .AsNoTracking()
            .Where(inventory =>
                inventory.AvailableStock > 0 &&
                inventory.AvailableStock <= inventory.ReorderLevel)
            .ToListAsync();
    }

    // Retrieve products that have no available stock.
    public async Task<List<Inventory>> GetOutOfStockAsync()
    {
        return await _context.Inventories
            .Include(inventory => inventory.Product)
            .AsNoTracking()
            .Where(inventory => inventory.AvailableStock == 0)
            .ToListAsync();
    }

    // Add a new inventory record.
    public async Task AddAsync(Inventory inventory)
    {
        await _context.Inventories.AddAsync(inventory);
    }

    // Save inventory changes.
    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}
