using Catalog.Application.DTOs.Products;
using Catalog.Application.Interfaces.Repositories;
using Catalog.Application.Interfaces.Services;
using Catalog.Domain.Entities;

namespace Catalog.Application.Services;

public sealed class ProductService : IProductService
{
    private readonly IProductRepository _productRepository;

    public ProductService(IProductRepository productRepository)
    {
        _productRepository = productRepository;
    }

    public async Task<ProductResponse> CreateAsync(
        CreateProductRequest request)
    {
        var sku = request.Sku.Trim().ToUpperInvariant();

        if (await _productRepository.SkuExistsAsync(sku))
        {
            throw new InvalidOperationException(
                "A product with this SKU already exists.");
        }

        var product = new Product
        {
            Id = Guid.CreateVersion7(),
            Sku = sku,
            Name = request.Name.Trim(),
            Description = request.Description.Trim(),
            Price = request.Price,
            Currency = request.Currency.Trim().ToUpperInvariant(),
            IsActive = true,
            Version = 1,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        var stockItem = new StockItem
        {
            ProductId = product.Id,
            OnHand = 0,
            Reserved = 0,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        await _productRepository.AddAsync(product);
        await _productRepository.AddStockItemAsync(stockItem);
        
        await _productRepository.SaveChangesAsync();

        return new ProductResponse(
            product.Id,
            product.Sku,
            product.Name,
            product.Description,
            product.Price,
            product.Currency,
            product.IsActive);
    }
}