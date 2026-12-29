namespace Catalog.Domain.Entities;

public class StockItem
{
    public Guid ProductId { get; set; }
    // Total quantity currently in inventory.
    public int OnHand { get; set; }
    // Quantity temporarily set aside for pending orders.
    public int Reserved { get; set; }

    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    public int Available => OnHand - Reserved;
}