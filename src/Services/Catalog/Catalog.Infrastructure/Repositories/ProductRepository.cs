using Catalog.Application.Interfaces.Repositories;
using Catalog.Domain.Entities;
using Catalog.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Catalog.Infrastructure.Repositories;

public sealed class ProductRepository : IProductRepository
{
    private readonly CatalogDbContext _context;

    public ProductRepository(CatalogDbContext context)
    {
        _context = context;
    }

    // Checks whether an SKU exists.
    public async Task<bool> SkuExistsAsync(string sku)
    {
        return await _context.Products
            .AnyAsync(p => p.Sku == sku);
    }
    // Adds a product.
    public async Task AddAsync(Product product)
    {
        await _context.Products.AddAsync(product);
    }

    public async Task AddStockItemAsync(StockItem stockItem)
    {
        await _context.StockItems.AddAsync(stockItem);
    }
    
    // Saves changes to PostgreSQL.
    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}