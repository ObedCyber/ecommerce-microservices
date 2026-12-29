namespace Catalog.Application.Exceptions;

public sealed class InsufficientStockException : Exception
{
    public InsufficientStockException()
        : base("Cannot remove more stock than is available.")
    {
    }
}
