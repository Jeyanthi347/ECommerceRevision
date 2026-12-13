
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

using ECommerceRevision_API.DTOs.Auth;

using Xunit;

namespace ECommerceRevision_Tests.IntegrationTests;

public class AuthIntegrationTests
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public AuthIntegrationTests(
        CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    // Generate a unique email for each test.
    private static string GenerateEmail()
    {
        return $"customer_{Guid.NewGuid():N}@test.com";
    }

    // Test 1: Customer registration succeeds.
    [Fact]
    public async Task Register_WithValidData_ReturnsOk()
    {
        var dto = new RegisterDto
        {
            FullName = "Integration Customer",
            Email = GenerateEmail(),
            Password = "Customer@12345"
        };

        var response = await _client.PostAsJsonAsync(
            "/api/auth/register",
            dto);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<AuthResponseDto>();

        Assert.NotNull(result);
        Assert.Equal(dto.FullName, result.FullName);
        Assert.Equal(dto.Email, result.Email);
        Assert.False(string.IsNullOrWhiteSpace(result.AccessToken));
        Assert.Contains("Customer", result.Roles);
    }

    // Test 2: Duplicate email registration returns BadRequest.
    [Fact]
    public async Task Register_WithDuplicateEmail_ReturnsBadRequest()
    {
        var email = GenerateEmail();

        var dto = new RegisterDto
        {
            FullName = "Integration Customer",
            Email = email,
            Password = "Customer@12345"
        };

        var firstResponse = await _client.PostAsJsonAsync(
            "/api/auth/register",
            dto);

        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);

        var secondResponse = await _client.PostAsJsonAsync(
            "/api/auth/register",
            dto);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            secondResponse.StatusCode);
    }

    // Test 3: Invalid registration data returns BadRequest.
    [Fact]
    public async Task Register_WithInvalidData_ReturnsBadRequest()
    {
        var dto = new RegisterDto
        {
            FullName = "",
            Email = "invalid-email",
            Password = "123"
        };

        var response = await _client.PostAsJsonAsync(
            "/api/auth/register",
            dto);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    // Test 4: Customer login with valid credentials succeeds.
    [Fact]
    public async Task Login_WithValidCredentials_ReturnsOk()
    {
        var email = GenerateEmail();
        const string password = "Customer@12345";

        var registerDto = new RegisterDto
        {
            FullName = "Login Test Customer",
            Email = email,
            Password = password
        };

        var registerResponse = await _client.PostAsJsonAsync(
            "/api/auth/register",
            registerDto);

        Assert.Equal(
            HttpStatusCode.OK,
            registerResponse.StatusCode);

        var loginDto = new LoginDto
        {
            Email = email,
            Password = password
        };

        var loginResponse = await _client.PostAsJsonAsync(
            "/api/auth/login",
            loginDto);

        Assert.Equal(
            HttpStatusCode.OK,
            loginResponse.StatusCode);

        var result = await loginResponse.Content
            .ReadFromJsonAsync<AuthResponseDto>();

        Assert.NotNull(result);
        Assert.Equal(email, result.Email);
        Assert.False(string.IsNullOrWhiteSpace(result.AccessToken));
        Assert.Contains("Customer", result.Roles);
    }

    // Test 5: Incorrect password returns Unauthorized.
    [Fact]
    public async Task Login_WithIncorrectPassword_ReturnsUnauthorized()
    {
        var email = GenerateEmail();

        var registerDto = new RegisterDto
        {
            FullName = "Password Test Customer",
            Email = email,
            Password = "Customer@12345"
        };

        var registerResponse = await _client.PostAsJsonAsync(
            "/api/auth/register",
            registerDto);

        Assert.Equal(
            HttpStatusCode.OK,
            registerResponse.StatusCode);

        var loginDto = new LoginDto
        {
            Email = email,
            Password = "WrongPassword@123"
        };

        var response = await _client.PostAsJsonAsync(
            "/api/auth/login",
            loginDto);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    // Test 6: Accessing current user without JWT returns Unauthorized.
    [Fact]
    public async Task GetCurrentUser_WithoutToken_ReturnsUnauthorized()
    {
        var response = await _client.GetAsync("/api/auth/me");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    // Test 7: Accessing current user with an invalid JWT returns Unauthorized.
    [Fact]
    public async Task GetCurrentUser_WithInvalidToken_ReturnsUnauthorized()
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            "/api/auth/me");

        request.Headers.Authorization =
            new AuthenticationHeaderValue(
                "Bearer",
                "this-is-not-a-valid-jwt");

        var response = await _client.SendAsync(request);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    // Test 8: Accessing current user with valid JWT returns Ok.
    [Fact]
    public async Task GetCurrentUser_WithValidToken_ReturnsOk()
    {
        var email = GenerateEmail();

        var registerDto = new RegisterDto
        {
            FullName = "Authenticated Customer",
            Email = email,
            Password = "Customer@12345"
        };

        // Register customer.
        var registerResponse = await _client.PostAsJsonAsync(
            "/api/auth/register",
            registerDto);

        Assert.Equal(
            HttpStatusCode.OK,
            registerResponse.StatusCode);

        // Read authentication response.
        var authResult = await registerResponse.Content
            .ReadFromJsonAsync<AuthResponseDto>();

        Assert.NotNull(authResult);

        Assert.False(
            string.IsNullOrWhiteSpace(authResult.AccessToken),
            "Registration returned an empty access token.");

        // Create authenticated request.
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            "/api/auth/me");

        request.Headers.Authorization =
            new AuthenticationHeaderValue(
                "Bearer",
                authResult.AccessToken);

        // Send request.
        var response = await _client.SendAsync(request);

        // Read response details before asserting.
        var responseBody = await response.Content.ReadAsStringAsync();

        var challengeDetails = string.Join(
            ", ",
            response.Headers.WwwAuthenticate.Select(
                header => header.ToString()));

        // Detailed failure message.
        Assert.True(
            response.StatusCode == HttpStatusCode.OK,
            $"Expected OK but received {(int)response.StatusCode} " +
            $"({response.StatusCode}). " +
            $"Authentication challenge: {challengeDetails}. " +
            $"Response body: {responseBody}");

        // Verify response JSON.
        using var json = JsonDocument.Parse(responseBody);

        var root = json.RootElement;

        Assert.Equal(
            authResult.UserId,
            root.GetProperty("userId").GetString());

        Assert.Equal(
            email,
            root.GetProperty("email").GetString());

        Assert.Contains(
            "Customer",
            root.GetProperty("roles")
                .EnumerateArray()
                .Select(role => role.GetString()));
    }
}
