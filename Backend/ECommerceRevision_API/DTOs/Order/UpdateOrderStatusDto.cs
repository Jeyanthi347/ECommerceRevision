
using System.ComponentModel.DataAnnotations;

namespace ECommerceRevision_API.DTOs.Order;

public class UpdateOrderStatusDto
{
    [Required]
    [StringLength(30)]
    public string OrderStatus { get; set; } = string.Empty;
}
