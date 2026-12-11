
using ECommerceRevision_API.DTOs.Dashboard;
using ECommerceRevision_API.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerceRevision_API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class DashboardController : ControllerBase
{
    private readonly IDashboardService _dashboardService;

    public DashboardController(IDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    // GET: api/dashboard/summary
    [HttpGet("summary")]
    public async Task<ActionResult<DashboardSummaryDto>> GetSummary()
    {
        var summary = await _dashboardService.GetSummaryAsync();

        return Ok(summary);
    }

    // GET: api/dashboard/statistics/sales
    [HttpGet("statistics/sales")]
    public async Task<ActionResult<List<SalesStatisticsDto>>> GetSalesStatistics()
    {
        var statistics = await _dashboardService.GetSalesStatisticsAsync();

        return Ok(statistics);
    }

    // GET: api/dashboard/statistics/orders
    [HttpGet("statistics/orders")]
    public async Task<ActionResult<List<OrderStatusSummaryDto>>> GetOrderStatusSummary()
    {
        var statistics = await _dashboardService.GetOrderStatusSummaryAsync();

        return Ok(statistics);
    }

    // GET: api/dashboard/reports/low-stock
    [HttpGet("reports/low-stock")]
    public async Task<ActionResult<List<LowStockReportDto>>> GetLowStockReport()
    {
        var report = await _dashboardService.GetLowStockReportAsync();

        return Ok(report);
    }
}
