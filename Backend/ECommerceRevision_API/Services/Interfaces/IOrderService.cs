
using ECommerceRevision_API.DTOs.Order;

namespace ECommerceRevision_API.Services.Interfaces;

public interface IOrderService
{
    Task<OrderResponseDto> CheckoutAsync(
        string userId,
        CheckoutRequestDto dto);

    Task<List<OrderResponseDto>> GetMyOrdersAsync(
        string userId);

    Task<OrderResponseDto?> GetMyOrderByIdAsync(
        string userId,
        int orderId);

    Task<OrderResponseDto?> CancelOrderAsync(
        string userId,
        int orderId);

    Task<List<OrderResponseDto>> GetAllOrdersAsync();

    Task<OrderResponseDto?> UpdateOrderStatusAsync(
        int orderId,
        UpdateOrderStatusDto dto);
}
