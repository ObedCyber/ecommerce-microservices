using Catalog.Domain.Entities;

namespace Catalog.Application.Interfaces.Repositories;

public interface IInventoryRepository
{
    Task<StockItem?> GetByProductIdAsync(Guid productId, CancellationToken cancellationToken = default);

    Task AddAdjustmentAsync(StockAdjustment adjustment, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);

     Task ExecuteInTransactionAsync(
        Func<Task> operation,
        CancellationToken cancellationToken = default);
}