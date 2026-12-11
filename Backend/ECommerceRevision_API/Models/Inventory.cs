namespace ECommerceRevision_API.Models;

public class Inventory
{
    public int InventoryId { get; set; }

    public int ProductId { get; set; }

    public int AvailableStock { get; set; }

    public int ReorderLevel { get; set; } = 5;

    public DateTime LastUpdated { get; set; } = DateTime.UtcNow;

    // Navigation property
    public Product Product { get; set; } = null!;
}