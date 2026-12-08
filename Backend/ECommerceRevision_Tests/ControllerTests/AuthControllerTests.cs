
using System.Security.Claims;

using ECommerceRevision_API.Controllers;
using ECommerceRevision_API.DTOs.Auth;
using ECommerceRevision_API.DTOs.Auth;
using ECommerceRevision_API.Services.Interfaces;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

using Moq;
using Xunit;

namespace ECommerceRevision_Tests.ControllerTests;

public class AuthControllerTests
{
    private readonly Mock<IAuthService> _authServiceMock;
    private readonly AuthController _controller;

    public AuthControllerTests()
    {
        _authServiceMock = new Mock<IAuthService>();

        _controller = new AuthController(
            _authServiceMock.Object);
    }

    // Test 1: Successful registration
    [Fact]
    public async Task Register_ValidData_ReturnsOk()
    {
        // Arrange
        var dto = new RegisterDto
        {
            FullName = "Test Customer",
            Email = "customer@test.com",
            Password = "Test@12345"
        };

        var response = new AuthResponseDto
        {
            UserId = "user-1",
            FullName = "Test Customer",
            Email = "customer@test.com",
            AccessToken = "sample-token",
            ExpiresAt = DateTime.UtcNow.AddMinutes(60),
            Roles = new List<string> { "Customer" }
        };

        _authServiceMock
            .Setup(service => service.RegisterAsync(dto))
            .ReturnsAsync(response);

        // Act
        var result = await _controller.Register(dto);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);

        Assert.Equal(200, okResult.StatusCode);
        Assert.Equal(response, okResult.Value);

        _authServiceMock.Verify(
            service => service.RegisterAsync(dto),
            Times.Once);
    }

    // Test 2: Duplicate email registration
    [Fact]
    public async Task Register_DuplicateEmail_ReturnsBadRequest()
    {
        // Arrange
        var dto = new RegisterDto
        {
            FullName = "Test Customer",
            Email = "customer@test.com",
            Password = "Test@12345"
        };

        _authServiceMock
            .Setup(service => service.RegisterAsync(dto))
            .ThrowsAsync(new InvalidOperationException(
                "An account with this email already exists."));

        // Act
        var result = await _controller.Register(dto);

        // Assert
        var badRequestResult =
            Assert.IsType<BadRequestObjectResult>(result);

        Assert.Equal(400, badRequestResult.StatusCode);
    }

    // Test 3: Successful login
    [Fact]
    public async Task Login_ValidCredentials_ReturnsOk()
    {
        // Arrange
        var dto = new LoginDto
        {
            Email = "customer@test.com",
            Password = "Test@12345"
        };

        var response = new AuthResponseDto
        {
            UserId = "user-1",
            FullName = "Test Customer",
            Email = "customer@test.com",
            AccessToken = "sample-token",
            ExpiresAt = DateTime.UtcNow.AddMinutes(60),
            Roles = new List<string> { "Customer" }
        };

        _authServiceMock
            .Setup(service => service.LoginAsync(dto))
            .ReturnsAsync(response);

        // Act
        var result = await _controller.Login(dto);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);

        Assert.Equal(200, okResult.StatusCode);
        Assert.Equal(response, okResult.Value);
    }

    // Test 4: Invalid login credentials
    [Fact]
    public async Task Login_InvalidCredentials_ReturnsUnauthorized()
    {
        // Arrange
        var dto = new LoginDto
        {
            Email = "customer@test.com",
            Password = "WrongPassword@123"
        };

        _authServiceMock
            .Setup(service => service.LoginAsync(dto))
            .ReturnsAsync((AuthResponseDto?)null);

        // Act
        var result = await _controller.Login(dto);

        // Assert
        var unauthorizedResult =
            Assert.IsType<UnauthorizedObjectResult>(result);

        Assert.Equal(401, unauthorizedResult.StatusCode);
    }

    // Test 5: Authenticated user can access current user details
    [Fact]
    public void GetCurrentUser_AuthenticatedUser_ReturnsUserDetails()
    {
        // Arrange
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, "user-1"),
            new(ClaimTypes.Name, "Test Customer"),
            new(ClaimTypes.Email, "customer@test.com"),
            new(ClaimTypes.Role, "Customer")
        };

        var identity = new ClaimsIdentity(
            claims,
            "TestAuthentication");

        var user = new ClaimsPrincipal(identity);

        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = user
            }
        };

        // Act
        var result = _controller.GetCurrentUser();

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);

        Assert.NotNull(okResult.Value);
    }
}
