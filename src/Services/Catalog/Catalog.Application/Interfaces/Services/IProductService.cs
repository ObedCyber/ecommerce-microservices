using Catalog.Application.DTOs.Products;

namespace Catalog.Application.Interfaces.Services;

public interface IProductService
{
    Task<ProductResponse> CreateAsync(CreateProductRequest request);
}