using Catalog.Domain.Enums;

namespace Catalog.Domain.Entities;

public class Reservation
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    // one reservation record per order.
    public Guid OrderId { get; set; }

    public ReservationStatus Status { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
        = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAt { get; set; }
        = DateTimeOffset.UtcNow;
}