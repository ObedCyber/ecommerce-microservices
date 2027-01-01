namespace Ecommerce.Contracts.Events.Orders;

public sealed record OrderItem(
    Guid ProductId,
    int Quantity);