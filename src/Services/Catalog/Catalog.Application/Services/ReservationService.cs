using Catalog.Application.DTOs.Reservations;
using Catalog.Application.Interfaces.Repositories;
using Catalog.Application.Interfaces.Services;
using Catalog.Domain.Entities;
using Catalog.Domain.Enums;
using Catalog.Application.Interfaces.Messaging;
using Ecommerce.Contracts.Events.Inventory;

namespace Catalog.Application.Services;

public sealed class ReservationService : IReservationService
{
    private readonly IReservationRepository _reservationRepository;
    private readonly IOutboxWriter _outboxWriter;

    public ReservationService(
        IReservationRepository reservationRepository,
        IOutboxWriter outboxWriter)
    {
        _reservationRepository = reservationRepository;
        _outboxWriter = outboxWriter;
    }

    public async Task<ReservationResult> ReserveAsync(
        Guid orderId,
        IReadOnlyList<ReservationItemRequest> items,
        Guid correlationId,
        CancellationToken cancellationToken = default)
    {
        // Check the order and product details before using them.
        if (orderId == Guid.Empty)
        {
            throw new ArgumentException("OrderId is required.");
        }

        if (items is null || items.Count == 0)
        {
            throw new ArgumentException("An order must contain at least one product.");
        }

        if (items.Any(i => i.ProductId == Guid.Empty || i.Quantity <= 0))
        {
            throw new ArgumentException("Each product must have a valid ID and positive quantity.");
        }

        // Combine duplicate products in the same order.
        var groupedItems = items
            .GroupBy(i => i.ProductId)
            .Select(g => new ReservationItemRequest(
                g.Key,
                g.Sum(i => i.Quantity)))
            .ToList();

        ReservationResult? result = null;

        // Keep the stock check and reservation updates in one transaction.
        await _reservationRepository.ExecuteInTransactionAsync(
            async () =>
            {
                // Check if the order was already processed.
                var existingReservation = await _reservationRepository.GetByOrderIdAsync(
                        orderId,
                        cancellationToken);

                if (existingReservation is not null)
                {
                    result = ReservationResult.Duplicate(
                        existingReservation.Status == ReservationStatus.Reserved ||
                        existingReservation.Status == ReservationStatus.Committed);

                    return;
                }

                // Load and lock the stock records to prevent overselling.
                var stockItems =
                    await _reservationRepository.GetStockItemsForUpdateAsync(
                        groupedItems.Select(i => i.ProductId),
                        cancellationToken);

                var stockLookup = stockItems.ToDictionary(s => s.ProductId);

                var unavailableProductIds = new List<Guid>();

                // Find products that are missing or do not have enough stock.
                foreach (var item in groupedItems)
                {
                    if (!stockLookup.TryGetValue(item.ProductId, out var stockItem))
                    {
                        unavailableProductIds.Add(item.ProductId);
                        continue;
                    }

                    if (stockItem.Available < item.Quantity)
                    {
                        unavailableProductIds.Add(item.ProductId);
                    }
                }

                if (unavailableProductIds.Count > 0)
                {
                    // Save the rejected order so it is not processed again.
                    var rejectedReservation = new Reservation
                    {
                        Id = Guid.CreateVersion7(),
                        OrderId = orderId,
                        Status = ReservationStatus.Rejected,
                        CreatedAt = DateTimeOffset.UtcNow,
                        UpdatedAt = DateTimeOffset.UtcNow
                    };

                    await _reservationRepository.AddReservationAsync(
                        rejectedReservation,
                        cancellationToken);

                    // Generate and Add InventoryReservationFailed to outbox.
                    var failedEvent = new InventoryReservationFailed(
                        MessageId: Guid.CreateVersion7(),
                        CorrelationId: correlationId,
                        OrderId: orderId,
                        OccurredAt: DateTimeOffset.UtcNow,
                        UnavailableProductIds: unavailableProductIds);

                    await _outboxWriter.AddAsync(
                        failedEvent,
                        cancellationToken);

                    await _reservationRepository.SaveChangesAsync(
                        cancellationToken);

                    result = ReservationResult.Failed(
                        unavailableProductIds);

                    return;
                }

                // Reserve all requested products.
                var reservation = new Reservation
                {
                    Id = Guid.CreateVersion7(),
                    OrderId = orderId,
                    Status = ReservationStatus.Reserved,
                    CreatedAt = DateTimeOffset.UtcNow,
                    UpdatedAt = DateTimeOffset.UtcNow
                };

                var reservationLines = new List<ReservationLine>();

                // Increase reserved stock and create a line for each product.
                foreach (var item in groupedItems)
                {
                    var stockItem = stockLookup[item.ProductId];

                    stockItem.Reserved += item.Quantity;
                    stockItem.UpdatedAt = DateTimeOffset.UtcNow;

                    reservationLines.Add(new ReservationLine
                    {
                        ReservationId = reservation.Id,
                        ProductId = item.ProductId,
                        Quantity = item.Quantity
                    });
                }

                // Save the reservation and its product lines together.
                await _reservationRepository.AddReservationAsync(
                    reservation,
                    cancellationToken);

                await _reservationRepository.AddReservationLinesAsync(
                    reservationLines,
                    cancellationToken);

                var reservedEvent = new InventoryReserved(
                    MessageId: Guid.CreateVersion7(),
                    CorrelationId: correlationId,
                    OrderId: orderId,
                    OccurredAt: DateTimeOffset.UtcNow);

                await _outboxWriter.AddAsync(
                    reservedEvent,
                    cancellationToken);

                await _reservationRepository.SaveChangesAsync(
                    cancellationToken);

                result = ReservationResult.Success();
            },
            cancellationToken);

        return result!;
    }
}