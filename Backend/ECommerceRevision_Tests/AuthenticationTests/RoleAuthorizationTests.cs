
using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using ECommerceRevision_API.DTOs.Product;
using ECommerceRevision_API.Services.Interfaces;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Builder;

namespace ECommerceRevision_Tests.AuthenticationTests;

public class RoleAuthorizationTests : IDisposable
{
    private readonly Mock<IProductService> _productService;
    private readonly TestServer _server;
    private readonly HttpClient _client;

    public RoleAuthorizationTests()
    {
        _productService = new Mock<IProductService>();

        _productService
            .Setup(service => service.GetAllAsync())
            .ReturnsAsync(new List<ProductResponseDto>());

        _productService
            .Setup(service => service.CreateAsync(
                It.IsAny<CreateProductDto>()))
            .ReturnsAsync(new ProductResponseDto
            {
                ProductId = 1,
                ProductName = "Test Product",
                SKU = "TEST-001",
                Price = 100,
                StockQuantity = 5,
                CategoryId = 5,
                CategoryName = "Electronics",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            });

        var builder = new WebHostBuilder()
            .ConfigureServices(services =>
            {
                services.AddRouting();

                services.AddControllers()
                    .AddApplicationPart(
                        typeof(ECommerceRevision_API.Controllers.ProductsController).Assembly);

                services.AddSingleton(_productService.Object);

                services
                    .AddAuthentication("Test")
                    .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(
                        "Test",
                        options => { });

                services.AddAuthorization();
            })
            .Configure(app =>
            {
                app.UseRouting();

                app.UseAuthentication();
                app.UseAuthorization();

                app.UseEndpoints(endpoints =>
                {
                    endpoints.MapControllers();
                });
            });

        _server = new TestServer(builder);
        _client = _server.CreateClient();
    }

    [Fact]
    public async Task GetProducts_WithoutToken_ReturnsUnauthorized()
    {
        // Act
        var response = await _client.GetAsync("/api/products");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetProducts_AsCustomer_ReturnsOk()
    {
        // Arrange
        SetUserRole("Customer");

        // Act
        var response = await _client.GetAsync("/api/products");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task CreateProduct_AsCustomer_ReturnsForbidden()
    {
        // Arrange
        SetUserRole("Customer");

        var product = """
        {
            "productName": "Test Product",
            "description": "Test description",
            "sku": "TEST-001",
            "price": 100,
            "stockQuantity": 5,
            "categoryId": 5
        }
        """;

        using var content = new StringContent(
            product,
            Encoding.UTF8,
            "application/json");

        // Act
        var response = await _client.PostAsync(
            "/api/products",
            content);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task CreateProduct_AsAdmin_ReturnsCreated()
    {
        // Arrange
        SetUserRole("Admin");

        var product = """
        {
            "productName": "Test Product",
            "description": "Test description",
            "sku": "TEST-001",
            "price": 100,
            "stockQuantity": 5,
            "categoryId": 5
        }
        """;

        using var content = new StringContent(
            product,
            Encoding.UTF8,
            "application/json");

        // Act
        var response = await _client.PostAsync(
            "/api/products",
            content);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    private void SetUserRole(string role)
    {
        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Test", role);
    }

    public void Dispose()
    {
        _client.Dispose();
        _server.Dispose();
    }
}

public class TestAuthHandler
    : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public TestAuthHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : base(options, logger, encoder)
    {
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var authorizationHeader = Request.Headers.Authorization.ToString();

        if (string.IsNullOrWhiteSpace(authorizationHeader))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var parts = authorizationHeader.Split(' ', 2);

        if (parts.Length != 2 || parts[0] != "Test")
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, "test-user-id"),
            new Claim(ClaimTypes.Name, "Test User"),
            new Claim(ClaimTypes.Role, parts[1])
        };

        var identity = new ClaimsIdentity(claims, Scheme.Name);
        var principal = new ClaimsPrincipal(identity);

        var ticket = new AuthenticationTicket(principal, Scheme.Name);

        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
