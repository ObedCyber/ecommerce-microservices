using Catalog.Application.Interfaces.Repositories;
using Catalog.Domain.Entities;
using Catalog.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Catalog.Infrastructure.Repositories;

public sealed class ReservationRepository : IReservationRepository
{
    private readonly CatalogDbContext _context;

    public ReservationRepository(CatalogDbContext context)
    {
        _context = context;
    }

    public async Task<Reservation?> GetByOrderIdAsync(
        Guid orderId,
        CancellationToken cancellationToken = default)
    {
        // Return the reservation already recorded for this order, if any.
        return await _context.Reservations
            .FirstOrDefaultAsync(
                r => r.OrderId == orderId,
                cancellationToken);
    }

    public async Task<List<StockItem>> GetStockItemsForUpdateAsync(
        IEnumerable<Guid> productIds,
        CancellationToken cancellationToken = default)
    {
        // Lock products in the same order to help avoid deadlocks.
        var ids = productIds
            .Distinct()
            .OrderBy(id => id)
            .ToArray();

        var stockItems = new List<StockItem>();

        foreach (var productId in ids)
        {
            // Hold this stock row's lock until the transaction finishes.
            var stockItem = await _context.StockItems
                .FromSqlInterpolated(
                    $"""
                     SELECT *
                     FROM "StockItems"
                     WHERE "ProductId" = {productId}
                     FOR UPDATE
                     """)
                .FirstOrDefaultAsync(cancellationToken);

            if (stockItem is not null)
            {
                // Return only stock records that exist.
                stockItems.Add(stockItem);
            }
        }

        return stockItems;
    }

    public async Task AddReservationAsync(Reservation reservation, CancellationToken cancellationToken = default)
    {
        // Queue the reservation to be saved with the current database context.
        await _context.Reservations.AddAsync(reservation, cancellationToken);
    }

    public async Task AddReservationLinesAsync(
        IEnumerable<ReservationLine> lines,
        CancellationToken cancellationToken = default)
    {
        // Queue all product lines for the reservation.
        await _context.ReservationLines.AddRangeAsync(lines, cancellationToken);
    }

    public async Task SaveChangesAsync(
        CancellationToken cancellationToken = default)
    {
        // Write the queued changes to the database.
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task ExecuteInTransactionAsync(
        Func<Task> operation,
        CancellationToken cancellationToken = default)
    {
        // Commit all reservation changes together, or roll them back if the operation fails.
        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        await operation();

        await transaction.CommitAsync(cancellationToken);
    }
}