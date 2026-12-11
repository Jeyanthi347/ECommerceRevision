namespace ECommerceRevision_API.DTOs.Dashboard;

public class SalesStatisticsDto
{
    public DateTime Date { get; set; }

    public decimal TotalSales { get; set; }

    public int TotalOrders { get; set; }
}