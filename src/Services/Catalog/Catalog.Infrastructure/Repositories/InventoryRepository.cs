using Catalog.Application.Interfaces.Repositories;
using Catalog.Domain.Entities;
using Catalog.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Catalog.Infrastructure.Repositories;

public sealed class InventoryRepository : IInventoryRepository
{
    private readonly CatalogDbContext _context;

    public InventoryRepository(CatalogDbContext context)
    {
        _context = context;
    }

    public async Task<StockItem?> GetByProductIdAsync(
        Guid productId,
        CancellationToken cancellationToken = default)
    {
        return await _context.StockItems
        .FromSqlInterpolated(
            $"""
             SELECT *
             FROM "StockItems"
             WHERE "ProductId" = {productId}
             FOR UPDATE
             """)
        .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task AddAdjustmentAsync(
        StockAdjustment adjustment,
        CancellationToken cancellationToken = default)
    {
        await _context.StockAdjustments.AddAsync(
            adjustment,
            cancellationToken);
    }

    public async Task SaveChangesAsync(
        CancellationToken cancellationToken = default)
    {
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task ExecuteInTransactionAsync(
    Func<Task> operation,
    CancellationToken cancellationToken = default)
{
    await using var transaction =  await _context.Database.BeginTransactionAsync(cancellationToken);

    await operation();

    await transaction.CommitAsync(cancellationToken);
}
}