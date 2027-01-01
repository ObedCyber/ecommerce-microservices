namespace Ecommerce.Contracts.Events.Inventory;

public sealed record InventoryReserved(
    Guid MessageId,
    Guid CorrelationId,
    Guid OrderId,
    DateTimeOffset OccurredAt) : IMessage;
