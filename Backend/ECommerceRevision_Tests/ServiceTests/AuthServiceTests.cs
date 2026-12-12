
using ECommerceRevision_API.DTOs.Auth;
using ECommerceRevision_API.Models;
using ECommerceRevision_API.Services;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using Moq;
using Xunit;

namespace ECommerceRevision_Tests.ServiceTests;

public class AuthServiceTests
{
    private readonly Mock<UserManager<User>> _userManagerMock;
    private readonly Mock<SignInManager<User>> _signInManagerMock;
    private readonly Mock<ILogger<AuthService>> _loggerMock;

    private readonly IConfiguration _configuration;
    private readonly AuthService _authService;

    public AuthServiceTests()
    {
        var userStore = new Mock<IUserStore<User>>();

        _userManagerMock = new Mock<UserManager<User>>(
            userStore.Object,
            Mock.Of<IOptions<IdentityOptions>>(),
            Mock.Of<IPasswordHasher<User>>(),
            Array.Empty<IUserValidator<User>>(),
            Array.Empty<IPasswordValidator<User>>(),
            Mock.Of<ILookupNormalizer>(),
            Mock.Of<IdentityErrorDescriber>(),
            Mock.Of<IServiceProvider>(),
            Mock.Of<ILogger<UserManager<User>>>());

        _signInManagerMock = new Mock<SignInManager<User>>(
            _userManagerMock.Object,
            Mock.Of<IHttpContextAccessor>(),
            Mock.Of<IUserClaimsPrincipalFactory<User>>(),
            Mock.Of<IOptions<IdentityOptions>>(),
            Mock.Of<ILogger<SignInManager<User>>>(),
            Mock.Of<Microsoft.AspNetCore.Authentication.IAuthenticationSchemeProvider>(),
            Mock.Of<IUserConfirmation<User>>());

        // Mock the AuthService logger
        _loggerMock = new Mock<ILogger<AuthService>>();

        var settings = new Dictionary<string, string?>
        {
            ["Jwt:Key"] =
                "Trendora_Revision_Project_2026_SecureKey_123456789",

            ["Jwt:Issuer"] = "TrendoraAPI",
            ["Jwt:Audience"] = "TrendoraAngular",
            ["Jwt:ExpiryInMinutes"] = "60"
        };

        _configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(settings)
            .Build();

        // Create AuthService with mocked dependencies
        _authService = new AuthService(
            _userManagerMock.Object,
            _signInManagerMock.Object,
            _configuration,
            _loggerMock.Object);
    }

    // Test 1: Successful registration
    [Fact]
    public async Task RegisterAsync_ValidData_ReturnsAuthResponse()
    {
        // Arrange
        var dto = new RegisterDto
        {
            FullName = "Test Customer",
            Email = "customer@test.com",
            Password = "Test@12345"
        };

        _userManagerMock
            .Setup(x => x.FindByEmailAsync(dto.Email))
            .ReturnsAsync((User?)null);

        _userManagerMock
            .Setup(x => x.CreateAsync(
                It.IsAny<User>(),
                dto.Password))
            .ReturnsAsync(IdentityResult.Success);

        _userManagerMock
            .Setup(x => x.AddToRoleAsync(
                It.IsAny<User>(),
                "Customer"))
            .ReturnsAsync(IdentityResult.Success);

        _userManagerMock
            .Setup(x => x.GetRolesAsync(It.IsAny<User>()))
            .ReturnsAsync(new List<string> { "Customer" });

        // Act
        var result = await _authService.RegisterAsync(dto);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("Test Customer", result.FullName);
        Assert.Equal("customer@test.com", result.Email);
        Assert.NotEmpty(result.AccessToken);
        Assert.Contains("Customer", result.Roles);

        _userManagerMock.Verify(
            x => x.CreateAsync(
                It.IsAny<User>(),
                dto.Password),
            Times.Once);
    }

    // Test 2: Duplicate email registration
    [Fact]
    public async Task RegisterAsync_DuplicateEmail_ThrowsException()
    {
        // Arrange
        var dto = new RegisterDto
        {
            FullName = "Test Customer",
            Email = "existing@test.com",
            Password = "Test@12345"
        };

        _userManagerMock
            .Setup(x => x.FindByEmailAsync(dto.Email))
            .ReturnsAsync(new User
            {
                Email = dto.Email
            });

        // Act and Assert
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _authService.RegisterAsync(dto));

        Assert.Contains("already exists", exception.Message);

        _userManagerMock.Verify(
            x => x.CreateAsync(
                It.IsAny<User>(),
                It.IsAny<string>()),
            Times.Never);
    }

    // Test 3: Invalid registration password
    [Fact]
    public async Task RegisterAsync_InvalidPassword_ThrowsException()
    {
        // Arrange
        var dto = new RegisterDto
        {
            FullName = "Test Customer",
            Email = "customer@test.com",
            Password = "weak"
        };

        _userManagerMock
            .Setup(x => x.FindByEmailAsync(dto.Email))
            .ReturnsAsync((User?)null);

        _userManagerMock
            .Setup(x => x.CreateAsync(
                It.IsAny<User>(),
                dto.Password))
            .ReturnsAsync(IdentityResult.Failed(
                new IdentityError
                {
                    Description = "Password is too weak."
                }));

        // Act and Assert
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _authService.RegisterAsync(dto));

        Assert.Contains("Password is too weak", exception.Message);
    }

    // Test 4: Successful login
    [Fact]
    public async Task LoginAsync_ValidCredentials_ReturnsAuthResponse()
    {
        // Arrange
        var user = new User
        {
            Id = "user-1",
            FullName = "Test Customer",
            Email = "customer@test.com",
            UserName = "customer@test.com",
            IsActive = true
        };

        var dto = new LoginDto
        {
            Email = "customer@test.com",
            Password = "Test@12345"
        };

        _userManagerMock
            .Setup(x => x.FindByEmailAsync(dto.Email))
            .ReturnsAsync(user);

        _signInManagerMock
            .Setup(x => x.CheckPasswordSignInAsync(
                user,
                dto.Password,
                true))
            .ReturnsAsync(SignInResult.Success);

        _userManagerMock
            .Setup(x => x.GetRolesAsync(user))
            .ReturnsAsync(new List<string> { "Customer" });

        // Act
        var result = await _authService.LoginAsync(dto);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("Test Customer", result.FullName);
        Assert.Equal("customer@test.com", result.Email);
        Assert.NotEmpty(result.AccessToken);
        Assert.Contains("Customer", result.Roles);
    }

    // Test 5: Invalid login credentials
    [Fact]
    public async Task LoginAsync_InvalidPassword_ReturnsNull()
    {
        // Arrange
        var user = new User
        {
            Id = "user-1",
            Email = "customer@test.com",
            IsActive = true
        };

        var dto = new LoginDto
        {
            Email = "customer@test.com",
            Password = "WrongPassword@123"
        };

        _userManagerMock
            .Setup(x => x.FindByEmailAsync(dto.Email))
            .ReturnsAsync(user);

        _signInManagerMock
            .Setup(x => x.CheckPasswordSignInAsync(
                user,
                dto.Password,
                true))
            .ReturnsAsync(SignInResult.Failed);

        // Act
        var result = await _authService.LoginAsync(dto);

        // Assert
        Assert.Null(result);
    }
}
