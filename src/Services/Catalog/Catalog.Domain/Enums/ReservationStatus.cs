namespace Catalog.Domain.Enums;

public enum ReservationStatus
{
    // The requested stock has been temporarily set aside.
    Reserved,
    // The order was confirmed, and the reserved stock was permanently deducted.
    Committed,
    // The reservation was cancelled or released because the order failed.
    Released,
    // The reservation could not be created, usually because there wasn't enough stock.
    Rejected
}