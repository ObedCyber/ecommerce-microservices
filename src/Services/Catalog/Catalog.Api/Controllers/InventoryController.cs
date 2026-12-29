using Catalog.Application.DTOs.Inventory;
using Catalog.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Catalog.Api.Controllers;

[ApiController]
[Route("api/inventory")]
[Authorize(Roles = "Admin")]
public sealed class InventoryController : ControllerBase
{
    private readonly IInventoryService _inventoryService;

    public InventoryController(IInventoryService inventoryService)
    {
        _inventoryService = inventoryService;
    }

    [HttpPost("{productId:guid}/adjustments")]
    public async Task<IActionResult> AdjustStock(
        Guid productId,
        [FromBody] StockAdjustmentRequest request,
        CancellationToken cancellationToken)
    {
        // Get the administrator's ID from the validated JWT.
        var userId = User.FindFirst("sub")?.Value;

        if (!Guid.TryParse(userId, out var adminId))
        {
            return Unauthorized(new
            {
                message = "Invalid administrator identity."
            });
        }

        var result = await _inventoryService.AdjustStockAsync(
            productId,
            adminId,
            request,
            cancellationToken);

        return Ok(result);
    }
}