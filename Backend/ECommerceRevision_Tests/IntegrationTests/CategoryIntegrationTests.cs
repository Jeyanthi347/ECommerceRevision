
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using ECommerceRevision_API.Data;
using ECommerceRevision_API.DTOs.Auth;
using ECommerceRevision_API.DTOs.Category;
using ECommerceRevision_API.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ECommerceRevision_Tests.IntegrationTests;

public class CategoryIntegrationTests
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public CategoryIntegrationTests(
        CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    private static string GenerateEmail()
    {
        return $"category_{Guid.NewGuid():N}@test.com";
    }

    private static string GenerateCategoryName()
    {
        return $"Category_{Guid.NewGuid():N}";
    }

    private async Task<string> GetCustomerTokenAsync()
    {
        var registerDto = new RegisterDto
        {
            FullName = "Category Test Customer",
            Email = GenerateEmail(),
            Password = "Customer@12345"
        };

        var response = await _client.PostAsJsonAsync(
            "/api/auth/register", registerDto);

        response.EnsureSuccessStatusCode();

        var result =
            await response.Content.ReadFromJsonAsync<AuthResponseDto>();

        return result!.AccessToken;
    }

    private async Task<string> GetAdminTokenAsync()
    {
        var loginDto = new LoginDto
        {
            Email = "admin.integration@test.com",
            Password = "TestAdmin@12345"
        };

        var response = await _client.PostAsJsonAsync(
            "/api/auth/login", loginDto);

        response.EnsureSuccessStatusCode();

        var result =
            await response.Content.ReadFromJsonAsync<AuthResponseDto>();

        return result!.AccessToken;
    }

    private static HttpRequestMessage CreateRequest(
        HttpMethod method,
        string url,
        string token)
    {
        var request = new HttpRequestMessage(method, url);

        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        return request;
    }

    private async Task<int> CreateCategoryAsync(
        string token,
        string? categoryName = null)
    {
        var dto = new CreateCategoryDto
        {
            CategoryName = categoryName ?? GenerateCategoryName(),
            Description = "Integration test category"
        };

        using var request = CreateRequest(
            HttpMethod.Post,
            "/api/categories",
            token);

        request.Content = JsonContent.Create(dto);

        var response = await _client.SendAsync(request);

        response.EnsureSuccessStatusCode();

        var result =
            await response.Content.ReadFromJsonAsync<CategoryResponseDto>();

        return result!.CategoryId;
    }

    // 1. Get all categories as Customer.
    [Fact]
    public async Task GetAll_WithCustomerToken_ReturnsOk()
    {
        var token = await GetCustomerTokenAsync();

        using var request = CreateRequest(
            HttpMethod.Get,
            "/api/categories",
            token);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    // 2. Get category by valid ID.
    [Fact]
    public async Task GetById_WithValidId_ReturnsCategory()
    {
        var token = await GetAdminTokenAsync();

        var categoryId = await CreateCategoryAsync(token);

        using var request = CreateRequest(
            HttpMethod.Get,
            $"/api/categories/{categoryId}",
            token);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result =
            await response.Content.ReadFromJsonAsync<CategoryResponseDto>();

        Assert.NotNull(result);
        Assert.Equal(categoryId, result.CategoryId);
    }

    // 3. Get nonexistent category.
    [Fact]
    public async Task GetById_WithMissingId_ReturnsNotFound()
    {
        var token = await GetCustomerTokenAsync();

        using var request = CreateRequest(
            HttpMethod.Get,
            "/api/categories/999999",
            token);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // 4. Admin creates a category.
    [Fact]
    public async Task Create_WithAdminToken_ReturnsCreated()
    {
        var token = await GetAdminTokenAsync();

        var dto = new CreateCategoryDto
        {
            CategoryName = GenerateCategoryName(),
            Description = "Created through integration test"
        };

        using var request = CreateRequest(
            HttpMethod.Post,
            "/api/categories",
            token);

        request.Content = JsonContent.Create(dto);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var result =
            await response.Content.ReadFromJsonAsync<CategoryResponseDto>();

        Assert.NotNull(result);
        Assert.Equal(dto.CategoryName, result.CategoryName);
    }

    // 5. Customer cannot create a category.
    [Fact]
    public async Task Create_WithCustomerToken_ReturnsForbidden()
    {
        var token = await GetCustomerTokenAsync();

        var dto = new CreateCategoryDto
        {
            CategoryName = GenerateCategoryName(),
            Description = "Customer attempt"
        };

        using var request = CreateRequest(
            HttpMethod.Post,
            "/api/categories",
            token);

        request.Content = JsonContent.Create(dto);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    // 6. Duplicate category name is rejected.
    [Fact]
    public async Task Create_WithDuplicateName_ReturnsConflict()
    {
        var token = await GetAdminTokenAsync();

        var categoryName = GenerateCategoryName();

        await CreateCategoryAsync(token, categoryName);

        var dto = new CreateCategoryDto
        {
            CategoryName = categoryName,
            Description = "Duplicate category"
        };

        using var request = CreateRequest(
            HttpMethod.Post,
            "/api/categories",
            token);

        request.Content = JsonContent.Create(dto);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    // 7. Admin updates a category.
    [Fact]
    public async Task Update_WithValidData_ReturnsOk()
    {
        var token = await GetAdminTokenAsync();

        var categoryId = await CreateCategoryAsync(token);

        var dto = new UpdateCategoryDto
        {
            CategoryName = GenerateCategoryName(),
            Description = "Updated category description"
        };

        using var request = CreateRequest(
            HttpMethod.Put,
            $"/api/categories/{categoryId}",
            token);

        request.Content = JsonContent.Create(dto);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result =
            await response.Content.ReadFromJsonAsync<CategoryResponseDto>();

        Assert.NotNull(result);
        Assert.Equal(dto.CategoryName, result.CategoryName);
        Assert.Equal(dto.Description, result.Description);
    }

    // 8. Updating a missing category returns 404.
    [Fact]
    public async Task Update_WithMissingId_ReturnsNotFound()
    {
        var token = await GetAdminTokenAsync();

        var dto = new UpdateCategoryDto
        {
            CategoryName = GenerateCategoryName(),
            Description = "Missing category"
        };

        using var request = CreateRequest(
            HttpMethod.Put,
            "/api/categories/999999",
            token);

        request.Content = JsonContent.Create(dto);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // 9. Updating another category to an existing name returns 409.
    [Fact]
    public async Task Update_WithDuplicateName_ReturnsConflict()
    {
        var token = await GetAdminTokenAsync();

        var existingName = GenerateCategoryName();

        await CreateCategoryAsync(token, existingName);

        var anotherCategoryId =
            await CreateCategoryAsync(token);

        var dto = new UpdateCategoryDto
        {
            CategoryName = existingName,
            Description = "Duplicate update attempt"
        };

        using var request = CreateRequest(
            HttpMethod.Put,
            $"/api/categories/{anotherCategoryId}",
            token);

        request.Content = JsonContent.Create(dto);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    // 10. Updating a category with its own name is allowed.
    [Fact]
    public async Task Update_WithSameName_ReturnsOk()
    {
        var token = await GetAdminTokenAsync();

        var categoryName = GenerateCategoryName();

        var categoryId =
            await CreateCategoryAsync(token, categoryName);

        var dto = new UpdateCategoryDto
        {
            CategoryName = categoryName,
            Description = "Description changed"
        };

        using var request = CreateRequest(
            HttpMethod.Put,
            $"/api/categories/{categoryId}",
            token);

        request.Content = JsonContent.Create(dto);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    // 11. Delete a category without products.
    [Fact]
    public async Task Delete_WithoutProducts_ReturnsNoContent()
    {
        var token = await GetAdminTokenAsync();

        var categoryId = await CreateCategoryAsync(token);

        using var request = CreateRequest(
            HttpMethod.Delete,
            $"/api/categories/{categoryId}",
            token);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    // 12. Deleting a category containing products returns 409.
    [Fact]
    public async Task Delete_WithProducts_ReturnsConflict()
    {
        var token = await GetAdminTokenAsync();

        var categoryId = await CreateCategoryAsync(token);

        using var scope = _factory.Services.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var product = new Product
        {
            ProductName = "Category Integration Product",
            Description = "Product used for category deletion test",
            SKU = $"CAT-{Guid.NewGuid():N}",
            Price = 500,
            StockQuantity = 5,
            CategoryId = categoryId,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        dbContext.Products.Add(product);

        await dbContext.SaveChangesAsync();

        using var request = CreateRequest(
            HttpMethod.Delete,
            $"/api/categories/{categoryId}",
            token);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    // 13. Deleting a nonexistent category returns 404.
    [Fact]
    public async Task Delete_WithMissingId_ReturnsNotFound()
    {
        var token = await GetAdminTokenAsync();

        using var request = CreateRequest(
            HttpMethod.Delete,
            "/api/categories/999999",
            token);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // 14. No token cannot access categories.
    [Fact]
    public async Task GetAll_WithoutToken_ReturnsUnauthorized()
    {
        var response = await _client.GetAsync("/api/categories");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    // 15. Admin-only update cannot be performed by Customer.
    [Fact]
    public async Task Update_WithCustomerToken_ReturnsForbidden()
    {
        var adminToken = await GetAdminTokenAsync();

        var categoryId =
            await CreateCategoryAsync(adminToken);

        var customerToken = await GetCustomerTokenAsync();

        var dto = new UpdateCategoryDto
        {
            CategoryName = GenerateCategoryName(),
            Description = "Customer update attempt"
        };

        using var request = CreateRequest(
            HttpMethod.Put,
            $"/api/categories/{categoryId}",
            customerToken);

        request.Content = JsonContent.Create(dto);

        var response = await _client.SendAsync(request);

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }
}
