namespace Catalog.Application.Exceptions;

public sealed class InventoryNotFoundException : Exception
{
    public InventoryNotFoundException(Guid productId)
        : base($"Inventory not found for product {productId}.")
    {
    }
}