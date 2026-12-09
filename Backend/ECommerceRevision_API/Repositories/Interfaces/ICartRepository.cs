
using ECommerceRevision_API.Models;

namespace ECommerceRevision_API.Repositories.Interfaces;

public interface ICartRepository
{
    // Get the cart of a particular user.
    Task<Cart?> GetByUserIdAsync(string userId);

    // Find a cart item using cart ID and product ID.
    Task<CartItem?> GetCartItemAsync(int cartId, int productId);

    // Add a new cart.
    Task AddCartAsync(Cart cart);

    // Add a product to the cart.
    Task AddCartItemAsync(CartItem cartItem);

    // Update an existing cart item.
    Task UpdateCartItemAsync(CartItem cartItem);

    // Remove a cart item.
    Task RemoveCartItemAsync(CartItem cartItem);

    // Save database changes.
    Task<bool> SaveChangesAsync();
}
