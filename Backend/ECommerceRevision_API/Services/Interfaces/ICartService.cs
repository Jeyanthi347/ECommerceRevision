
using ECommerceRevision_API.DTOs.Cart;

namespace ECommerceRevision_API.Services.Interfaces;

public interface ICartService
{
    Task<CartResponseDto> GetCartAsync(string userId);

    Task<CartResponseDto> AddToCartAsync(
        string userId,
        AddToCartDto dto);

    Task<CartResponseDto?> UpdateCartItemAsync(
        string userId,
        int productId,
        UpdateCartItemDto dto);

    Task<CartResponseDto?> RemoveCartItemAsync(
        string userId,
        int productId);
}
