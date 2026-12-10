
using System.Security.Claims;
using ECommerceRevision_API.DTOs.Order;
using ECommerceRevision_API.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerceRevision_API.Controllers;

[Route("api/orders")]
[ApiController]
[Authorize]
public class OrdersController : ControllerBase
{
    private readonly IOrderService _orderService;

    public OrdersController(IOrderService orderService)
    {
        _orderService = orderService;
    }

    // Get the logged-in user's ID from JWT claims.
    private string GetUserId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedAccessException("User ID not found.");
    }

    // POST: api/orders/checkout
    [HttpPost("checkout")]
    [Authorize(Roles = "Customer")]
    public async Task<IActionResult> Checkout(
        [FromBody] CheckoutRequestDto dto)
    {
        try
        {
            var userId = GetUserId();

            var order = await _orderService.CheckoutAsync(userId, dto);

            return CreatedAtAction(
                nameof(GetMyOrderById),
                new { orderId = order.OrderId },
                order);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    // GET: api/orders/my-orders
    [HttpGet("my-orders")]
    [Authorize(Roles = "Customer")]
    public async Task<IActionResult> GetMyOrders()
    {
        var userId = GetUserId();

        var orders = await _orderService.GetMyOrdersAsync(userId);

        return Ok(orders);
    }

    // GET: api/orders/my-orders/{orderId}
    [HttpGet("my-orders/{orderId:int}")]
    [Authorize(Roles = "Customer")]
    public async Task<IActionResult> GetMyOrderById(int orderId)
    {
        var userId = GetUserId();

        var order = await _orderService.GetMyOrderByIdAsync(
            userId,
            orderId);

        if (order == null)
        {
            return NotFound(new { message = "Order not found." });
        }

        return Ok(order);
    }

    // PUT: api/orders/{orderId}/cancel
    [HttpPut("{orderId:int}/cancel")]
    [Authorize(Roles = "Customer")]
    public async Task<IActionResult> CancelOrder(int orderId)
    {
        try
        {
            var userId = GetUserId();

            var order = await _orderService.CancelOrderAsync(
                userId,
                orderId);

            if (order == null)
            {
                return NotFound(new { message = "Order not found." });
            }

            return Ok(order);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    // GET: api/orders
    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetAllOrders()
    {
        var orders = await _orderService.GetAllOrdersAsync();

        return Ok(orders);
    }

    // PUT: api/orders/{orderId}/status
    [HttpPut("{orderId:int}/status")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateOrderStatus(
        int orderId,
        [FromBody] UpdateOrderStatusDto dto)
    {
        try
        {
            var order = await _orderService.UpdateOrderStatusAsync(
                orderId,
                dto);

            if (order == null)
            {
                return NotFound(new { message = "Order not found." });
            }

            return Ok(order);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
