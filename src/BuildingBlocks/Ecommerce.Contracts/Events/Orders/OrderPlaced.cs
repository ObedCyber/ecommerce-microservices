namespace Ecommerce.Contracts.Events.Orders;

public sealed record OrderPlaced(
    Guid MessageId,
    Guid CorrelationId,
    Guid OrderId,
    DateTimeOffset OccurredAt,
    IReadOnlyList<OrderItem> Items);
