using ECommerceRevision_API.DTOs.Dashboard;
using ECommerceRevision_API.Repositories.Interfaces;
using ECommerceRevision_API.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace ECommerceRevision_Tests.ServiceTests;

public class DashboardServiceTests
{
    private readonly Mock<IDashboardRepository> _dashboardRepositoryMock;
    private readonly DashboardService _dashboardService;

    // Create a fresh mock repository and service for every test.
    public DashboardServiceTests()
    {
        _dashboardRepositoryMock = new Mock<IDashboardRepository>();

        _dashboardService = new DashboardService(
            _dashboardRepositoryMock.Object,
            NullLogger<DashboardService>.Instance);
    }

    // Test 1: Retrieve dashboard summary.
    [Fact]
    public async Task GetSummaryAsync_ShouldReturnDashboardSummary()
    {
        // Arrange
        var summary = new DashboardSummaryDto
        {
            TotalSales = 55000,
            TotalOrders = 10,
            TotalProducts = 25,
            TotalCustomers = 8
        };

        _dashboardRepositoryMock
            .Setup(repository => repository.GetSummaryAsync())
            .ReturnsAsync(summary);

        // Act
        var result = await _dashboardService.GetSummaryAsync();

        // Assert
        Assert.NotNull(result);
        Assert.Equal(55000, result.TotalSales);
        Assert.Equal(10, result.TotalOrders);
        Assert.Equal(25, result.TotalProducts);
        Assert.Equal(8, result.TotalCustomers);

        _dashboardRepositoryMock.Verify(
            repository => repository.GetSummaryAsync(),
            Times.Once);
    }

    // Test 2: Return zero values when the dashboard has no data.
    [Fact]
    public async Task GetSummaryAsync_ShouldReturnZeroValues_WhenNoDataExists()
    {
        // Arrange
        var summary = new DashboardSummaryDto
        {
            TotalSales = 0,
            TotalOrders = 0,
            TotalProducts = 0,
            TotalCustomers = 0
        };

        _dashboardRepositoryMock
            .Setup(repository => repository.GetSummaryAsync())
            .ReturnsAsync(summary);

        // Act
        var result = await _dashboardService.GetSummaryAsync();

        // Assert
        Assert.Equal(0, result.TotalSales);
        Assert.Equal(0, result.TotalOrders);
        Assert.Equal(0, result.TotalProducts);
        Assert.Equal(0, result.TotalCustomers);
    }

    // Test 3: Retrieve daily sales statistics.
    [Fact]
    public async Task GetSalesStatisticsAsync_ShouldReturnDailySalesStatistics()
    {
        // Arrange
        var statistics = new List<SalesStatisticsDto>
        {
            new SalesStatisticsDto
            {
                Date = new DateTime(2026, 12, 10),
                TotalSales = 50000,
                TotalOrders = 5
            },
            new SalesStatisticsDto
            {
                Date = new DateTime(2026, 12, 11),
                TotalSales = 75000,
                TotalOrders = 7
            }
        };

        _dashboardRepositoryMock
            .Setup(repository => repository.GetSalesStatisticsAsync())
            .ReturnsAsync(statistics);

        // Act
        var result = await _dashboardService.GetSalesStatisticsAsync();

        // Assert
        Assert.Equal(2, result.Count);

        Assert.Equal(
            new DateTime(2026, 12, 10),
            result[0].Date);

        Assert.Equal(50000, result[0].TotalSales);
        Assert.Equal(5, result[0].TotalOrders);

        Assert.Equal(75000, result[1].TotalSales);
        Assert.Equal(7, result[1].TotalOrders);

        _dashboardRepositoryMock.Verify(
            repository => repository.GetSalesStatisticsAsync(),
            Times.Once);
    }

    // Test 4: Return an empty list when no sales exist.
    [Fact]
    public async Task GetSalesStatisticsAsync_ShouldReturnEmptyList_WhenNoSalesExist()
    {
        // Arrange
        _dashboardRepositoryMock
            .Setup(repository => repository.GetSalesStatisticsAsync())
            .ReturnsAsync(new List<SalesStatisticsDto>());

        // Act
        var result = await _dashboardService.GetSalesStatisticsAsync();

        // Assert
        Assert.Empty(result);
    }

    // Test 5: Retrieve order statistics grouped by status.
    [Fact]
    public async Task GetOrderStatusSummaryAsync_ShouldReturnOrderStatistics()
    {
        // Arrange
        var statistics = new List<OrderStatusSummaryDto>
        {
            new OrderStatusSummaryDto
            {
                OrderStatus = "Pending",
                OrderCount = 4,
                TotalAmount = 40000
            },
            new OrderStatusSummaryDto
            {
                OrderStatus = "Delivered",
                OrderCount = 6,
                TotalAmount = 90000
            },
            new OrderStatusSummaryDto
            {
                OrderStatus = "Cancelled",
                OrderCount = 2,
                TotalAmount = 15000
            }
        };

        _dashboardRepositoryMock
            .Setup(repository => repository.GetOrderStatusSummaryAsync())
            .ReturnsAsync(statistics);

        // Act
        var result = await _dashboardService.GetOrderStatusSummaryAsync();

        // Assert
        Assert.Equal(3, result.Count);

        Assert.Equal("Pending", result[0].OrderStatus);
        Assert.Equal(4, result[0].OrderCount);
        Assert.Equal(40000, result[0].TotalAmount);

        Assert.Equal("Delivered", result[1].OrderStatus);
        Assert.Equal(6, result[1].OrderCount);
        Assert.Equal(90000, result[1].TotalAmount);

        Assert.Equal("Cancelled", result[2].OrderStatus);
        Assert.Equal(2, result[2].OrderCount);
        Assert.Equal(15000, result[2].TotalAmount);

        _dashboardRepositoryMock.Verify(
            repository => repository.GetOrderStatusSummaryAsync(),
            Times.Once);
    }

    // Test 6: Return an empty list when no orders exist.
    [Fact]
    public async Task GetOrderStatusSummaryAsync_ShouldReturnEmptyList_WhenNoOrdersExist()
    {
        // Arrange
        _dashboardRepositoryMock
            .Setup(repository => repository.GetOrderStatusSummaryAsync())
            .ReturnsAsync(new List<OrderStatusSummaryDto>());

        // Act
        var result = await _dashboardService.GetOrderStatusSummaryAsync();

        // Assert
        Assert.Empty(result);
    }

    // Test 7: Retrieve low-stock report.
    [Fact]
    public async Task GetLowStockReportAsync_ShouldReturnLowStockProducts()
    {
        // Arrange
        var report = new List<LowStockReportDto>
        {
            new LowStockReportDto
            {
                InventoryId = 1,
                ProductId = 2,
                ProductName = "Dell Inspiron Laptop",
                SKU = "LAP001",
                AvailableStock = 4,
                ReorderLevel = 5
            },
            new LowStockReportDto
            {
                InventoryId = 2,
                ProductId = 3,
                ProductName = "Admin Test Product",
                SKU = "ADMIN-ROLE-001",
                AvailableStock = 2,
                ReorderLevel = 5
            }
        };

        _dashboardRepositoryMock
            .Setup(repository => repository.GetLowStockReportAsync())
            .ReturnsAsync(report);

        // Act
        var result = await _dashboardService.GetLowStockReportAsync();

        // Assert
        Assert.Equal(2, result.Count);

        Assert.Equal("Dell Inspiron Laptop", result[0].ProductName);
        Assert.Equal("LAP001", result[0].SKU);
        Assert.Equal(4, result[0].AvailableStock);
        Assert.Equal(5, result[0].ReorderLevel);

        Assert.Equal("Admin Test Product", result[1].ProductName);
        Assert.Equal(2, result[1].AvailableStock);

        _dashboardRepositoryMock.Verify(
            repository => repository.GetLowStockReportAsync(),
            Times.Once);
    }

    // Test 8: Return an empty list when no low-stock products exist.
    [Fact]
    public async Task GetLowStockReportAsync_ShouldReturnEmptyList_WhenNoLowStockProductsExist()
    {
        // Arrange
        _dashboardRepositoryMock
            .Setup(repository => repository.GetLowStockReportAsync())
            .ReturnsAsync(new List<LowStockReportDto>());

        // Act
        var result = await _dashboardService.GetLowStockReportAsync();

        // Assert
        Assert.Empty(result);
    }
}