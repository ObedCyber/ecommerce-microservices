using Catalog.Domain.Entities;

namespace Catalog.Application.Interfaces.Repositories;

public interface IReservationRepository
{
    // Checks whether the order has already been processed.
    Task<Reservation?> GetByOrderIdAsync(Guid orderId, CancellationToken cancellationToken = default);
    // Retrieves and locks stock records for the requested products.
    Task<List<StockItem>> GetStockItemsForUpdateAsync(IEnumerable<Guid> productIds, CancellationToken cancellationToken = default);
    // Creates the reservation record
    Task AddReservationAsync(Reservation reservation, CancellationToken cancellationToken = default);
    // Saves the products and quantities being reserved.
    Task AddReservationLinesAsync(IEnumerable<ReservationLine> lines, CancellationToken cancellationToken = default);
    // Saves all changes.
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
    // Ensures everything happens in one database transaction.
    Task ExecuteInTransactionAsync(Func<Task> operation, CancellationToken cancellationToken = default);
}