using Ecommerce.Contracts;

namespace Catalog.Application.Interfaces.Messaging;

public interface IOutboxWriter
{
    Task AddAsync<T>(
        T message,
        CancellationToken cancellationToken = default) where T :IMessage;
}