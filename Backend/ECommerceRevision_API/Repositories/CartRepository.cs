
using ECommerceRevision_API.Data;
using ECommerceRevision_API.Models;
using ECommerceRevision_API.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ECommerceRevision_API.Repositories;

public class CartRepository : ICartRepository
{
    private readonly ApplicationDbContext _context;

    public CartRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    // Get a user's cart with its products.
    public async Task<Cart?> GetByUserIdAsync(string userId)
    {
        return await _context.Carts
            .Include(cart => cart.CartItems)
                .ThenInclude(cartItem => cartItem.Product)
            .FirstOrDefaultAsync(cart => cart.UserId == userId);
    }

    // Find an existing product in a cart.
    public async Task<CartItem?> GetCartItemAsync(
        int cartId,
        int productId)
    {
        return await _context.CartItems
            .Include(cartItem => cartItem.Product)
            .FirstOrDefaultAsync(cartItem =>
                cartItem.CartId == cartId &&
                cartItem.ProductId == productId);
    }

    // Create a new cart.
    public async Task AddCartAsync(Cart cart)
    {
        await _context.Carts.AddAsync(cart);
    }

    // Add a product to the cart.
    public async Task AddCartItemAsync(CartItem cartItem)
    {
        await _context.CartItems.AddAsync(cartItem);
    }

    // Update cart item quantity.
    public Task UpdateCartItemAsync(CartItem cartItem)
    {
        _context.CartItems.Update(cartItem);

        return Task.CompletedTask;
    }

    // Remove a product from the cart.
    public Task RemoveCartItemAsync(CartItem cartItem)
    {
        _context.CartItems.Remove(cartItem);

        return Task.CompletedTask;
    }

    // Save database changes.
    public async Task<bool> SaveChangesAsync()
    {
        return await _context.SaveChangesAsync() > 0;
    }
}
