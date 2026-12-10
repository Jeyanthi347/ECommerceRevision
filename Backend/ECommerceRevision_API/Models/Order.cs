
namespace ECommerceRevision_API.Models;

public class Order
{
    public int OrderId { get; set; }

    public string UserId { get; set; } = string.Empty;

    public DateTime OrderDate { get; set; } = DateTime.UtcNow;

    public decimal TotalAmount { get; set; }

    public string OrderStatus { get; set; } = "Pending";

    public string DeliveryAddress { get; set; } = string.Empty;

    // Navigation properties
    public User User { get; set; } = null!;

    public ICollection<OrderItem> OrderItems { get; set; }
        = new List<OrderItem>();

    public Payment? Payment { get; set; }
}
