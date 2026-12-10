
using System.ComponentModel.DataAnnotations;

namespace ECommerceRevision_API.DTOs.Order;

public class CheckoutRequestDto
{
    [Required]
    [StringLength(500, MinimumLength = 10)]
    public string DeliveryAddress { get; set; } = string.Empty;

    [Required]
    [StringLength(50)]
    public string PaymentMethod { get; set; } = string.Empty;
}
