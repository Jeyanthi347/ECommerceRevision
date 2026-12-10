
namespace ECommerceRevision_API.Models;

public class Payment
{
    public int PaymentId { get; set; }

    public int OrderId { get; set; }

    public string PaymentMethod { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public string PaymentStatus { get; set; } = "Pending";

    // Navigation property
    public Order Order { get; set; } = null!;
}
