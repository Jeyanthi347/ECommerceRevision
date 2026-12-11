using ECommerceRevision_API.DTOs.Dashboard;

namespace ECommerceRevision_API.Services.Interfaces;

public interface IDashboardService
{
    Task<DashboardSummaryDto> GetSummaryAsync();

    Task<List<SalesStatisticsDto>> GetSalesStatisticsAsync();

    Task<List<OrderStatusSummaryDto>> GetOrderStatusSummaryAsync();

    Task<List<LowStockReportDto>> GetLowStockReportAsync();
}