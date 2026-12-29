namespace Catalog.Domain.Entities;

public class StockAdjustment
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid ProductId { get; set; }
    // Number of units added or removed.
    public int QuantityDelta { get; set; }

    public string Reason { get; set; } = string.Empty;

    public Guid PerformedByUserId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
        = DateTimeOffset.UtcNow;
}