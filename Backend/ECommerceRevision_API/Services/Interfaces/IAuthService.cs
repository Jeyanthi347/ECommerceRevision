
using ECommerceRevision_API.DTOs.Auth;

namespace ECommerceRevision_API.Services.Interfaces;

public interface IAuthService
{
    Task<AuthResponseDto> RegisterAsync(RegisterDto dto);

    Task<AuthResponseDto?> LoginAsync(LoginDto dto);
}
