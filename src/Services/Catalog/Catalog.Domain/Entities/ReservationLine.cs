namespace Catalog.Domain.Entities;

public class ReservationLine
{
    // Identifies the reservation this line belongs to.
    public Guid ReservationId { get; set; }
    // Identifies the product being reserved.
    public Guid ProductId { get; set; }
    // Number of units reserved for that product.
    public int Quantity { get; set; }
}