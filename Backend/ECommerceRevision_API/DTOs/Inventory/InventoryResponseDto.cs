
namespace ECommerceRevision_API.DTOs.Inventory;

public class InventoryResponseDto
{
    public int InventoryId { get; set; }

    public int ProductId { get; set; }

    public string ProductName { get; set; } = string.Empty;

    public string SKU { get; set; } = string.Empty;

    public int AvailableStock { get; set; }

    public int ReorderLevel { get; set; }

    public DateTime LastUpdated { get; set; }

    public bool IsLowStock { get; set; }

    public bool IsOutOfStock { get; set; }
}
