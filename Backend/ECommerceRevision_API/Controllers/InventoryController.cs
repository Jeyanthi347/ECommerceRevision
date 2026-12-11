
using ECommerceRevision_API.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerceRevision_API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class InventoryController : ControllerBase
{
    private readonly IInventoryService _inventoryService;

    public InventoryController(IInventoryService inventoryService)
    {
        _inventoryService = inventoryService;
    }

    // GET: api/inventory
    // Only Admin can view all inventory records.
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var inventories = await _inventoryService.GetAllAsync();

        return Ok(inventories);
    }

    // GET: api/inventory/1
    // Retrieve inventory using Inventory ID.
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        try
        {
            var inventory = await _inventoryService.GetByIdAsync(id);

            if (inventory == null)
            {
                return NotFound(new
                {
                    message = "Inventory record not found."
                });
            }

            return Ok(inventory);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    // GET: api/inventory/low-stock
    // Retrieve products whose stock is at or below reorder level.
    [HttpGet("low-stock")]
    public async Task<IActionResult> GetLowStock()
    {
        var inventories = await _inventoryService.GetLowStockAsync();

        return Ok(inventories);
    }

    // GET: api/inventory/out-of-stock
    // Retrieve products with zero available stock.
    [HttpGet("out-of-stock")]
    public async Task<IActionResult> GetOutOfStock()
    {
        var inventories = await _inventoryService.GetOutOfStockAsync();

        return Ok(inventories);
    }

    // PUT: api/inventory/2/adjust-stock
    // Positive quantity adds stock.
    // Negative quantity removes stock.
    [HttpPut("{productId:int}/adjust-stock")]
    public async Task<IActionResult> AdjustStock(
        int productId,
        [FromBody] StockAdjustmentDto dto)
    {
        try
        {
            var inventory = await _inventoryService.AdjustStockAsync(
                productId,
                dto.Quantity,
                dto.Reason);

            if (inventory == null)
            {
                return NotFound(new
                {
                    message = "Inventory record not found for this product."
                });
            }

            return Ok(new
            {
                message = "Stock adjusted successfully.",
                inventory
            });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}

// Request model for stock adjustments.
public class StockAdjustmentDto
{
    public int Quantity { get; set; }

    public string? Reason { get; set; }
}
