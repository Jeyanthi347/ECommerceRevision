
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

using ECommerceRevision_API.DTOs.Auth;
using ECommerceRevision_API.Models;
using ECommerceRevision_API.Services.Interfaces;

using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;

namespace ECommerceRevision_API.Services;

public class AuthService : IAuthService
{
    private readonly UserManager<User> _userManager;
    private readonly SignInManager<User> _signInManager;
    private readonly IConfiguration _configuration;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        UserManager<User> userManager,
        SignInManager<User> signInManager,
        IConfiguration configuration,
        ILogger<AuthService> logger)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _configuration = configuration;
        _logger = logger;
    }

    // Register a new Customer
    public async Task<AuthResponseDto> RegisterAsync(RegisterDto dto)
    {
        _logger.LogInformation(
            "Customer registration process started.");

        try
        {
            // Check whether email already exists
            var existingUser =
                await _userManager.FindByEmailAsync(dto.Email);

            if (existingUser != null)
            {
                _logger.LogWarning(
                    "Registration rejected because the email is already registered.");

                throw new InvalidOperationException(
                    "An account with this email already exists.");
            }

            // Create new user
            var user = new User
            {
                FullName = dto.FullName.Trim(),
                Email = dto.Email.Trim(),
                UserName = dto.Email.Trim(),
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            // Identity hashes the password before storing it
            var result = await _userManager.CreateAsync(
                user,
                dto.Password);

            if (!result.Succeeded)
            {
                var errors = string.Join(
                    ", ",
                    result.Errors.Select(error => error.Description));

                _logger.LogWarning(
                    "Customer registration failed during account creation.");

                throw new InvalidOperationException(errors);
            }

            // Every public registration receives Customer role
            var roleResult = await _userManager.AddToRoleAsync(
                user,
                "Customer");

            if (!roleResult.Succeeded)
            {
                await _userManager.DeleteAsync(user);

                var errors = string.Join(
                    ", ",
                    roleResult.Errors.Select(error => error.Description));

                _logger.LogError(
                    "Customer role assignment failed for a newly registered user.");

                throw new InvalidOperationException(errors);
            }

            _logger.LogInformation(
                "Customer account created successfully. UserId: {UserId}",
                user.Id);

            // Generate JWT token
            return await GenerateAuthResponseAsync(user);
        }
        catch (InvalidOperationException)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Unexpected error occurred during customer registration.");

            throw;
        }
    }

    // Login an existing user
    public async Task<AuthResponseDto?> LoginAsync(LoginDto dto)
    {
        _logger.LogInformation(
            "User login process started.");

        try
        {
            var user = await _userManager.FindByEmailAsync(dto.Email);

            // Check whether user exists and is active
            if (user == null || !user.IsActive)
            {
                _logger.LogWarning(
                    "Login rejected because the account was not found or is inactive.");

                return null;
            }

            // Validate password and apply account lockout
            var signInResult =
                await _signInManager.CheckPasswordSignInAsync(
                    user,
                    dto.Password,
                    lockoutOnFailure: true);

            if (!signInResult.Succeeded)
            {
                _logger.LogWarning(
                    "Login failed for UserId: {UserId}. Authentication unsuccessful.",
                    user.Id);

                return null;
            }

            _logger.LogInformation(
                "User login successful. UserId: {UserId}",
                user.Id);

            // Generate JWT token
            return await GenerateAuthResponseAsync(user);
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Unexpected error occurred during user login.");

            throw;
        }
    }

    // Generate JWT authentication response
    private async Task<AuthResponseDto> GenerateAuthResponseAsync(
        User user)
    {
        var jwtSettings = _configuration.GetSection("Jwt");

        var secretKey = jwtSettings["Key"]
            ?? throw new InvalidOperationException(
                "JWT Key is missing.");

        var issuer = jwtSettings["Issuer"]
            ?? throw new InvalidOperationException(
                "JWT Issuer is missing.");

        var audience = jwtSettings["Audience"]
            ?? throw new InvalidOperationException(
                "JWT Audience is missing.");

        var expiryMinutes = int.Parse(
            jwtSettings["ExpiryInMinutes"] ?? "60");

        var roles = await _userManager.GetRolesAsync(user);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Email, user.Email ?? string.Empty),
            new(
                JwtRegisteredClaimNames.Jti,
                Guid.NewGuid().ToString())
        };

        // Include user roles in JWT
        foreach (var role in roles)
        {
            claims.Add(
                new Claim(ClaimTypes.Role, role));
        }

        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(secretKey));

        var credentials = new SigningCredentials(
            key,
            SecurityAlgorithms.HmacSha256);

        var expiresAt = DateTime.UtcNow.AddMinutes(
            expiryMinutes);

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: expiresAt,
            signingCredentials: credentials);

        var accessToken = new JwtSecurityTokenHandler()
            .WriteToken(token);

        _logger.LogInformation(
            "JWT authentication response generated. UserId: {UserId}",
            user.Id);

        return new AuthResponseDto
        {
            UserId = user.Id,
            FullName = user.FullName,
            Email = user.Email ?? string.Empty,
            AccessToken = accessToken,
            ExpiresAt = expiresAt,
            Roles = roles
        };
    }
}
