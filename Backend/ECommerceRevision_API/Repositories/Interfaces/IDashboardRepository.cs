
using ECommerceRevision_API.DTOs.Dashboard;

namespace ECommerceRevision_API.Repositories.Interfaces;

public interface IDashboardRepository
{
    // Retrieve Admin Dashboard summary.
    Task<DashboardSummaryDto> GetSummaryAsync();

    // Retrieve daily sales statistics.
    Task<List<SalesStatisticsDto>> GetSalesStatisticsAsync();

    // Retrieve order counts grouped by status.
    Task<List<OrderStatusSummaryDto>> GetOrderStatusSummaryAsync();

    // Retrieve products with low stock.
    Task<List<LowStockReportDto>> GetLowStockReportAsync();
}
