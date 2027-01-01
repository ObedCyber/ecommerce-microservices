using Catalog.Application.DTOs.Reservations;

namespace Catalog.Application.Interfaces.Services;

public interface IReservationService
{
    Task<ReservationResult> ReserveAsync(
        Guid orderId,
        IReadOnlyList<ReservationItemRequest> items,
        Guid correlationId,
        CancellationToken cancellationToken = default);
}