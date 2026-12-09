
using System.ComponentModel.DataAnnotations;

namespace ECommerceRevision_API.DTOs.Cart;

public class AddToCartDto
{
    [Required]
    [Range(1, int.MaxValue)]
    public int ProductId { get; set; }

    [Required]
    [Range(1, 100)]
    public int Quantity { get; set; }
}
