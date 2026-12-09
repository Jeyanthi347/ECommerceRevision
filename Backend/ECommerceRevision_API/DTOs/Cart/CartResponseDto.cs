
namespace ECommerceRevision_API.DTOs.Cart;

public class CartResponseDto
{
    public int CartId { get; set; }

    public List<CartItemResponseDto> Items { get; set; } = new();

    public int TotalItems { get; set; }

    public decimal TotalAmount { get; set; }
}
