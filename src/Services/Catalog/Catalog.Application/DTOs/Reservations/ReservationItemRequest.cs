namespace Catalog.Application.DTOs.Reservations;

public sealed record ReservationItemRequest(
    Guid ProductId,
    int Quantity);