using ECommerceRevision_API.DTOs.Dashboard;
using ECommerceRevision_API.Repositories.Interfaces;
using ECommerceRevision_API.Services.Interfaces;

namespace ECommerceRevision_API.Services;

public class DashboardService : IDashboardService
{
    private readonly IDashboardRepository _dashboardRepository;
    private readonly ILogger<DashboardService> _logger;

    public DashboardService(
        IDashboardRepository dashboardRepository,
        ILogger<DashboardService> logger)
    {
        _dashboardRepository = dashboardRepository;
        _logger = logger;
    }

    // Retrieve Admin Dashboard summary.
    public async Task<DashboardSummaryDto> GetSummaryAsync()
    {
        _logger.LogInformation(
            "Retrieving admin dashboard summary.");

        try
        {
            var summary =
                await _dashboardRepository.GetSummaryAsync();

            _logger.LogInformation(
                "Admin dashboard summary retrieved successfully.");

            return summary;
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Failed to retrieve admin dashboard summary.");

            throw;
        }
    }

    // Retrieve daily sales statistics.
    public async Task<List<SalesStatisticsDto>>
        GetSalesStatisticsAsync()
    {
        _logger.LogInformation(
            "Retrieving daily sales statistics.");

        try
        {
            var statistics =
                await _dashboardRepository.GetSalesStatisticsAsync();

            _logger.LogInformation(
                "Retrieved {Count} daily sales statistics records.",
                statistics.Count);

            return statistics;
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Failed to retrieve daily sales statistics.");

            throw;
        }
    }

    // Retrieve order status summary.
    public async Task<List<OrderStatusSummaryDto>>
        GetOrderStatusSummaryAsync()
    {
        _logger.LogInformation(
            "Retrieving order status summary.");

        try
        {
            var summary =
                await _dashboardRepository.GetOrderStatusSummaryAsync();

            _logger.LogInformation(
                "Retrieved {Count} order status summary records.",
                summary.Count);

            return summary;
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Failed to retrieve order status summary.");

            throw;
        }
    }

    // Retrieve low-stock report.
    public async Task<List<LowStockReportDto>>
        GetLowStockReportAsync()
    {
        _logger.LogInformation(
            "Retrieving low-stock report.");

        try
        {
            var report =
                await _dashboardRepository.GetLowStockReportAsync();

            _logger.LogInformation(
                "Retrieved {Count} low-stock report records.",
                report.Count);

            return report;
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Failed to retrieve low-stock report.");

            throw;
        }
    }
}