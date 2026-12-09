
using System.Security.Claims;

using ECommerceRevision_API.DTOs.Cart;
using ECommerceRevision_API.Services.Interfaces;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerceRevision_API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Customer")]
public class CartController : ControllerBase
{
    private readonly ICartService _cartService;

    public CartController(ICartService cartService)
    {
        _cartService = cartService;
    }

    // GET: api/cart
    [HttpGet]
    public async Task<IActionResult> GetCart()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var cart = await _cartService.GetCartAsync(userId);

        return Ok(cart);
    }

    // POST: api/cart/items
    [HttpPost("items")]
    public async Task<IActionResult> AddToCart(
        [FromBody] AddToCartDto dto)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        try
        {
            var cart = await _cartService.AddToCartAsync(userId, dto);

            return Ok(cart);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    // PUT: api/cart/items/{productId}
    [HttpPut("items/{productId:int}")]
    public async Task<IActionResult> UpdateCartItem(
        int productId,
        [FromBody] UpdateCartItemDto dto)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        try
        {
            var cart = await _cartService.UpdateCartItemAsync(
                userId,
                productId,
                dto);

            if (cart == null)
            {
                return NotFound(new
                {
                    message = "Cart or cart item not found."
                });
            }

            return Ok(cart);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    // DELETE: api/cart/items/{productId}
    [HttpDelete("items/{productId:int}")]
    public async Task<IActionResult> RemoveCartItem(int productId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var cart = await _cartService.RemoveCartItemAsync(
            userId,
            productId);

        if (cart == null)
        {
            return NotFound(new
            {
                message = "Cart or cart item not found."
            });
        }

        return Ok(cart);
    }
}
