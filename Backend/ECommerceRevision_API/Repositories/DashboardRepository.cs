
using ECommerceRevision_API.Data;
using ECommerceRevision_API.DTOs.Dashboard;
using ECommerceRevision_API.Repositories.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ECommerceRevision_API.Repositories;

public class DashboardRepository : IDashboardRepository
{
    private readonly ApplicationDbContext _context;
    private readonly RoleManager<IdentityRole> _roleManager;

    public DashboardRepository(
        ApplicationDbContext context,
        RoleManager<IdentityRole> roleManager)
    {
        _context = context;
        _roleManager = roleManager;
    }

    // Retrieve Admin Dashboard summary.
    public async Task<DashboardSummaryDto> GetSummaryAsync()
    {
        decimal totalSales = await _context.Payments
            .Where(payment =>
                payment.PaymentStatus == "Successful" &&
                payment.Order.OrderStatus != "Cancelled")
            .SumAsync(payment => (decimal?)payment.Amount) ?? 0;

        int totalOrders = await _context.Orders
            .CountAsync();

        int totalProducts = await _context.Products
            .CountAsync();

        var customerRole = await _roleManager
            .FindByNameAsync("Customer");

        int totalCustomers = 0;

        if (customerRole != null)
        {
            totalCustomers = await _context.UserRoles
                .CountAsync(userRole =>
                    userRole.RoleId == customerRole.Id);
        }

        return new DashboardSummaryDto
        {
            TotalSales = totalSales,
            TotalOrders = totalOrders,
            TotalProducts = totalProducts,
            TotalCustomers = totalCustomers
        };
    }

    // Retrieve daily sales statistics.
    public async Task<List<SalesStatisticsDto>> GetSalesStatisticsAsync()
    {
        return await _context.Payments
            .Where(payment =>
                payment.PaymentStatus == "Successful" &&
                payment.Order.OrderStatus != "Cancelled")
            .GroupBy(payment => payment.Order.OrderDate.Date)
            .Select(group => new SalesStatisticsDto
            {
                Date = group.Key,
                TotalSales = group.Sum(payment => payment.Amount),
                TotalOrders = group
                    .Select(payment => payment.OrderId)
                    .Distinct()
                    .Count()
            })
            .OrderByDescending(item => item.Date)
            .ToListAsync();
    }

    // Retrieve order counts grouped by status.
    public async Task<List<OrderStatusSummaryDto>> GetOrderStatusSummaryAsync()
    {
        return await _context.Orders
            .GroupBy(order => order.OrderStatus)
            .Select(group => new OrderStatusSummaryDto
            {
                OrderStatus = group.Key,
                OrderCount = group.Count(),
                TotalAmount = group.Sum(order => order.TotalAmount)
            })
            .OrderBy(item => item.OrderStatus)
            .ToListAsync();
    }

    // Retrieve products with low stock.
    public async Task<List<LowStockReportDto>> GetLowStockReportAsync()
    {
        return await _context.Inventories
            .AsNoTracking()
            .Where(inventory =>
                inventory.AvailableStock > 0 &&
                inventory.AvailableStock <= inventory.ReorderLevel)
            .Select(inventory => new LowStockReportDto
            {
                InventoryId = inventory.InventoryId,
                ProductId = inventory.ProductId,
                ProductName = inventory.Product.ProductName,
                SKU = inventory.Product.SKU,
                AvailableStock = inventory.AvailableStock,
                ReorderLevel = inventory.ReorderLevel
            })
            .OrderBy(item => item.AvailableStock)
            .ToListAsync();
    }
}
