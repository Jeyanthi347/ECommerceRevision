namespace ECommerceRevision_API.DTOs.Dashboard;

public class OrderStatusSummaryDto
{
    public string OrderStatus { get; set; } = string.Empty;

    public int OrderCount { get; set; }

    public decimal TotalAmount { get; set; }
}