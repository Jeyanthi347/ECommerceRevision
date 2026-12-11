using ECommerceRevision_API.DTOs.Dashboard;
using ECommerceRevision_API.Repositories.Interfaces;
using ECommerceRevision_API.Services.Interfaces;

namespace ECommerceRevision_API.Services;

public class DashboardService : IDashboardService
{
    private readonly IDashboardRepository _dashboardRepository;

    public DashboardService(IDashboardRepository dashboardRepository)
    {
        _dashboardRepository = dashboardRepository;
    }

    // Retrieve Admin Dashboard summary.
    public async Task<DashboardSummaryDto> GetSummaryAsync()
    {
        return await _dashboardRepository.GetSummaryAsync();
    }

    // Retrieve daily sales statistics.
    public async Task<List<SalesStatisticsDto>> GetSalesStatisticsAsync()
    {
        return await _dashboardRepository.GetSalesStatisticsAsync();
    }

    // Retrieve order status summary.
    public async Task<List<OrderStatusSummaryDto>> GetOrderStatusSummaryAsync()
    {
        return await _dashboardRepository.GetOrderStatusSummaryAsync();
    }

    // Retrieve low-stock report.
    public async Task<List<LowStockReportDto>> GetLowStockReportAsync()
    {
        return await _dashboardRepository.GetLowStockReportAsync();
    }
}