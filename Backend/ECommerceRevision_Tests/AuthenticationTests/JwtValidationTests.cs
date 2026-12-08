
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

using Microsoft.IdentityModel.Tokens;

using Xunit;

namespace ECommerceRevision_Tests.AuthenticationTests;

public class JwtValidationTests
{
    private const string SecretKey =
        "Trendora_Revision_Project_2026_SecureKey_123456789";

    private const string Issuer = "TrendoraAPI";

    private const string Audience = "TrendoraAngular";

    // Creates a JWT token for testing
    private static string GenerateToken(
        string secretKey,
        string issuer,
        string audience,
        DateTime expiresAt)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, "user-1"),
            new(ClaimTypes.Name, "Test Customer"),
            new(ClaimTypes.Role, "Customer")
        };

        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(secretKey));

        var credentials = new SigningCredentials(
            key,
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: expiresAt,
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    // Validates a JWT token using the supplied settings
    private static bool ValidateToken(
        string token,
        string secretKey,
        string issuer,
        string audience)
    {
        var validationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,

            ValidIssuer = issuer,
            ValidAudience = audience,

            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(secretKey)),

            ClockSkew = TimeSpan.Zero
        };

        var handler = new JwtSecurityTokenHandler();

        try
        {
            handler.ValidateToken(
                token,
                validationParameters,
                out _);

            return true;
        }
        catch (SecurityTokenException)
        {
            return false;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    // Test 1: Valid token is accepted
    [Fact]
    public void ValidateToken_ValidToken_ReturnsTrue()
    {
        // Arrange
        var token = GenerateToken(
            SecretKey,
            Issuer,
            Audience,
            DateTime.UtcNow.AddMinutes(30));

        // Act
        var result = ValidateToken(
            token,
            SecretKey,
            Issuer,
            Audience);

        // Assert
        Assert.True(result);
    }

    // Test 2: Incorrect signing key is rejected
    [Fact]
    public void ValidateToken_InvalidSigningKey_ReturnsFalse()
    {
        // Arrange
        var token = GenerateToken(
            SecretKey,
            Issuer,
            Audience,
            DateTime.UtcNow.AddMinutes(30));

        // Act
        var result = ValidateToken(
            token,
            "DifferentSigningKey_12345678901234567890",
            Issuer,
            Audience);

        // Assert
        Assert.False(result);
    }

    // Test 3: Incorrect issuer is rejected
    [Fact]
    public void ValidateToken_InvalidIssuer_ReturnsFalse()
    {
        // Arrange
        var token = GenerateToken(
            SecretKey,
            Issuer,
            Audience,
            DateTime.UtcNow.AddMinutes(30));

        // Act
        var result = ValidateToken(
            token,
            SecretKey,
            "WrongIssuer",
            Audience);

        // Assert
        Assert.False(result);
    }

    // Test 4: Incorrect audience is rejected
    [Fact]
    public void ValidateToken_InvalidAudience_ReturnsFalse()
    {
        // Arrange
        var token = GenerateToken(
            SecretKey,
            Issuer,
            Audience,
            DateTime.UtcNow.AddMinutes(30));

        // Act
        var result = ValidateToken(
            token,
            SecretKey,
            Issuer,
            "WrongAudience");

        // Assert
        Assert.False(result);
    }

    // Test 5: Expired token is rejected
    [Fact]
    public void ValidateToken_ExpiredToken_ReturnsFalse()
    {
        // Arrange
        var token = GenerateToken(
            SecretKey,
            Issuer,
            Audience,
            DateTime.UtcNow.AddMinutes(-10));

        // Act
        var result = ValidateToken(
            token,
            SecretKey,
            Issuer,
            Audience);

        // Assert
        Assert.False(result);
    }
}
