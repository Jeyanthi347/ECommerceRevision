namespace ECommerceRevision_API.DTOs.Dashboard;

public class LowStockReportDto
{
    public int InventoryId { get; set; }

    public int ProductId { get; set; }

    public string ProductName { get; set; } = string.Empty;

    public string SKU { get; set; } = string.Empty;

    public int AvailableStock { get; set; }

    public int ReorderLevel { get; set; }
}