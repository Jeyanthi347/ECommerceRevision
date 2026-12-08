
namespace ECommerceRevision_API.DTOs.Auth;

public class AuthResponseDto
{
    public string UserId { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string AccessToken { get; set; } = string.Empty;

    public DateTime ExpiresAt { get; set; }

    public IList<string> Roles { get; set; } = new List<string>();
}
