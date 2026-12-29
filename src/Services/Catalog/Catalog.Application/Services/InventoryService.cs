using Catalog.Application.DTOs.Inventory;
using Catalog.Application.Exceptions;
using Catalog.Application.Interfaces.Repositories;
using Catalog.Application.Interfaces.Services;
using Catalog.Domain.Entities;

namespace Catalog.Application.Services;

public sealed class InventoryService : IInventoryService
{
    private readonly IInventoryRepository _inventoryRepository;

    public InventoryService(IInventoryRepository inventoryRepository)
    {
        _inventoryRepository = inventoryRepository;
    }

    public async Task<StockAdjustmentResponse> AdjustStockAsync(
    Guid productId,
    Guid adminId,
    StockAdjustmentRequest request,
    CancellationToken cancellationToken = default)
    {
        if (request.QuantityDelta == 0)
        {
            throw new ArgumentException(
                "QuantityDelta cannot be zero.");
        }

        if (string.IsNullOrWhiteSpace(request.Reason))
        {
            throw new ArgumentException(
                "A reason is required.");
        }

        StockAdjustmentResponse? response = null;

        await _inventoryRepository.ExecuteInTransactionAsync(
            async () =>
            {
                var stockItem =
                    await _inventoryRepository.GetByProductIdAsync(
                        productId,
                        cancellationToken) ?? throw new InventoryNotFoundException(productId);
                var newOnHand = checked(
                    stockItem.OnHand + request.QuantityDelta);

                if (newOnHand < stockItem.Reserved)
                {
                    throw new InsufficientStockException();
                }

                stockItem.OnHand = newOnHand;
                stockItem.UpdatedAt = DateTimeOffset.UtcNow;

                var adjustment = new StockAdjustment
                {
                    Id = Guid.CreateVersion7(),
                    ProductId = productId,
                    QuantityDelta = request.QuantityDelta,
                    Reason = request.Reason.Trim(),
                    PerformedByUserId = adminId,
                    CreatedAt = DateTimeOffset.UtcNow
                };

                await _inventoryRepository.AddAdjustmentAsync(
                    adjustment,
                    cancellationToken);

                await _inventoryRepository.SaveChangesAsync(
                    cancellationToken);

                response = new StockAdjustmentResponse(
                    stockItem.ProductId,
                    stockItem.OnHand,
                    stockItem.Reserved,
                    stockItem.Available,
                    adjustment.QuantityDelta,
                    adjustment.Reason);
            },
            cancellationToken);

        return response!;
    }
}