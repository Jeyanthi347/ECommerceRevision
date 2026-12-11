
namespace ECommerceRevision_API.Models;

public class Product
{
    public int ProductId { get; set; }

    public string ProductName { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string SKU { get; set; } = string.Empty;

    public decimal Price { get; set; }

    // Existing stock property retained for Cart and Order services.
    public int StockQuantity { get; set; }

    public int CategoryId { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Many Products belong to one Category.
    public Category Category { get; set; } = null!;

    // One Product has one Inventory record.
    public Inventory Inventory { get; set; } = null!;
}
