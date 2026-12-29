namespace Catalog.Application.DTOs.Inventory;

public sealed record StockAdjustmentResponse(
    Guid ProductId,
    int OnHand,
    int Reserved,
    int Available,
    int QuantityDelta,
    string Reason);