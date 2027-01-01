namespace Ecommerce.Contracts.Events.Inventory;

public sealed record InventoryReservationFailed(
    Guid MessageId,
    Guid CorrelationId,
    Guid OrderId,
    DateTimeOffset OccurredAt,
    IReadOnlyList<Guid> UnavailableProductIds) : IMessage;