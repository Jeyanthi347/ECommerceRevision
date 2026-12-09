
using ECommerceRevision_API.DTOs.Cart;
using ECommerceRevision_API.Models;
using ECommerceRevision_API.Repositories.Interfaces;
using ECommerceRevision_API.Services.Interfaces;

namespace ECommerceRevision_API.Services;

public class CartService : ICartService
{
    private readonly ICartRepository _cartRepository;
    private readonly IProductRepository _productRepository;

    public CartService(
        ICartRepository cartRepository,
        IProductRepository productRepository)
    {
        _cartRepository = cartRepository;
        _productRepository = productRepository;
    }

    // Get the customer's cart
    public async Task<CartResponseDto> GetCartAsync(string userId)
    {
        var cart = await _cartRepository.GetByUserIdAsync(userId);

        if (cart == null)
        {
            return new CartResponseDto();
        }

        return MapToCartResponseDto(cart);
    }

    // Add a product to the cart
    public async Task<CartResponseDto> AddToCartAsync(
        string userId,
        AddToCartDto dto)
    {
        var product = await _productRepository.GetByIdAsync(dto.ProductId);

        if (product == null || !product.IsActive)
        {
            throw new InvalidOperationException(
                "Product not found or inactive.");
        }

        if (product.StockQuantity < dto.Quantity)
        {
            throw new InvalidOperationException(
                "Insufficient product stock.");
        }

        var cart = await _cartRepository.GetByUserIdAsync(userId);

        // Create a cart if the customer does not have one
        if (cart == null)
        {
            cart = new Cart
            {
                UserId = userId,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            await _cartRepository.AddCartAsync(cart);

            await _cartRepository.SaveChangesAsync();
        }

        // Check whether the product already exists in the cart
        var existingItem = await _cartRepository.GetCartItemAsync(
            cart.CartId,
            dto.ProductId);

        if (existingItem != null)
        {
            int updatedQuantity = existingItem.Quantity + dto.Quantity;

            if (updatedQuantity > product.StockQuantity)
            {
                throw new InvalidOperationException(
                    "Requested quantity exceeds available stock.");
            }

            existingItem.Quantity = updatedQuantity;

            await _cartRepository.UpdateCartItemAsync(existingItem);
        }
        else
        {
            var cartItem = new CartItem
            {
                CartId = cart.CartId,
                ProductId = dto.ProductId,
                Quantity = dto.Quantity,
                AddedAt = DateTime.UtcNow
            };

            await _cartRepository.AddCartItemAsync(cartItem);
        }

        cart.UpdatedAt = DateTime.UtcNow;

        await _cartRepository.SaveChangesAsync();

        return await GetCartAsync(userId);
    }

    // Update the quantity of an existing cart item
    public async Task<CartResponseDto?> UpdateCartItemAsync(
        string userId,
        int productId,
        UpdateCartItemDto dto)
    {
        var cart = await _cartRepository.GetByUserIdAsync(userId);

        if (cart == null)
        {
            return null;
        }

        var cartItem = await _cartRepository.GetCartItemAsync(
            cart.CartId,
            productId);

        if (cartItem == null)
        {
            return null;
        }

        if (cartItem.Product == null || !cartItem.Product.IsActive)
        {
            throw new InvalidOperationException(
                "Product not found or inactive.");
        }

        if (dto.Quantity > cartItem.Product.StockQuantity)
        {
            throw new InvalidOperationException(
                "Requested quantity exceeds available stock.");
        }

        cartItem.Quantity = dto.Quantity;
        cart.UpdatedAt = DateTime.UtcNow;

        await _cartRepository.UpdateCartItemAsync(cartItem);

        await _cartRepository.SaveChangesAsync();

        return await GetCartAsync(userId);
    }

    // Remove a product from the cart
    public async Task<CartResponseDto?> RemoveCartItemAsync(
        string userId,
        int productId)
    {
        var cart = await _cartRepository.GetByUserIdAsync(userId);

        if (cart == null)
        {
            return null;
        }

        var cartItem = await _cartRepository.GetCartItemAsync(
            cart.CartId,
            productId);

        if (cartItem == null)
        {
            return null;
        }

        await _cartRepository.RemoveCartItemAsync(cartItem);

        cart.UpdatedAt = DateTime.UtcNow;

        await _cartRepository.SaveChangesAsync();

        return await GetCartAsync(userId);
    }

    // Convert Cart entity into CartResponseDto
    private static CartResponseDto MapToCartResponseDto(Cart cart)
    {
        var items = cart.CartItems.Select(item =>
            new CartItemResponseDto
            {
                CartItemId = item.CartItemId,
                ProductId = item.ProductId,
                ProductName = item.Product.ProductName,
                SKU = item.Product.SKU,
                UnitPrice = item.Product.Price,
                Quantity = item.Quantity,
                SubTotal = item.Product.Price * item.Quantity
            }).ToList();

        return new CartResponseDto
        {
            CartId = cart.CartId,
            Items = items,
            TotalItems = items.Sum(item => item.Quantity),
            TotalAmount = items.Sum(item => item.SubTotal)
        };
    }
}
