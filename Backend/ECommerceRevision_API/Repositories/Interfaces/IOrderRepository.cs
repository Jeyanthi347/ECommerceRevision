
using ECommerceRevision_API.Models;

namespace ECommerceRevision_API.Repositories.Interfaces;

public interface IOrderRepository
{
    Task<Cart?> GetCartByUserIdAsync(string userId);

    Task<Order?> GetByIdAsync(int orderId);

    Task<List<Order>> GetOrdersByUserIdAsync(string userId);

    Task<List<Order>> GetAllOrdersAsync();

    Task AddAsync(Order order);

    Task<bool> SaveChangesAsync();
}
