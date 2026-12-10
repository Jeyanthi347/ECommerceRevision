
using ECommerceRevision_API.Data;
using ECommerceRevision_API.Models;
using ECommerceRevision_API.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ECommerceRevision_API.Repositories;

public class OrderRepository : IOrderRepository
{
    private readonly ApplicationDbContext _context;

    public OrderRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    // Get the logged-in user's cart with its items and products.
    public async Task<Cart?> GetCartByUserIdAsync(string userId)
    {
        return await _context.Carts
            .Include(cart => cart.CartItems)
                .ThenInclude(item => item.Product)
            .FirstOrDefaultAsync(cart => cart.UserId == userId);
    }

    // Get a specific order with its items, products, and payment.
    public async Task<Order?> GetByIdAsync(int orderId)
    {
        return await _context.Orders
            .Include(order => order.OrderItems)
                .ThenInclude(item => item.Product)
            .Include(order => order.Payment)
            .FirstOrDefaultAsync(order => order.OrderId == orderId);
    }

    // Get all orders belonging to a particular customer.
    public async Task<List<Order>> GetOrdersByUserIdAsync(string userId)
    {
        return await _context.Orders
            .Where(order => order.UserId == userId)
            .Include(order => order.OrderItems)
                .ThenInclude(item => item.Product)
            .Include(order => order.Payment)
            .OrderByDescending(order => order.OrderDate)
            .AsNoTracking()
            .ToListAsync();
    }

    // Get all orders for the admin.
    public async Task<List<Order>> GetAllOrdersAsync()
    {
        return await _context.Orders
            .Include(order => order.OrderItems)
                .ThenInclude(item => item.Product)
            .Include(order => order.Payment)
            .OrderByDescending(order => order.OrderDate)
            .AsNoTracking()
            .ToListAsync();
    }

    // Add a new order.
    public async Task AddAsync(Order order)
    {
        await _context.Orders.AddAsync(order);
    }

    // Save all pending database changes.
    public async Task<bool> SaveChangesAsync()
    {
        return await _context.SaveChangesAsync() > 0;
    }
}
