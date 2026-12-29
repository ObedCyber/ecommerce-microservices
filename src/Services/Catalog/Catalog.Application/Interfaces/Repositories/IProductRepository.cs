using Catalog.Domain.Entities;

namespace Catalog.Application.Interfaces.Repositories;

public interface IProductRepository
{
    Task<bool> SkuExistsAsync(string sku);
    Task AddAsync(Product product);
    Task AddStockItemAsync(StockItem stockItem);
    Task SaveChangesAsync();
}
