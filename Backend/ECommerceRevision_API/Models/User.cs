
using Microsoft.AspNetCore.Identity;

namespace ECommerceRevision_API.Models;

public class User : IdentityUser
{
    public string FullName { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
