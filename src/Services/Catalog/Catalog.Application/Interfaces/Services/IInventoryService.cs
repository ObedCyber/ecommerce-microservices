using Catalog.Application.DTOs.Inventory;

namespace Catalog.Application.Interfaces.Services;

public interface IInventoryService
{
    Task<StockAdjustmentResponse> AdjustStockAsync(
        Guid productId,
        Guid adminId,
        StockAdjustmentRequest request,
        CancellationToken cancellationToken = default);
}