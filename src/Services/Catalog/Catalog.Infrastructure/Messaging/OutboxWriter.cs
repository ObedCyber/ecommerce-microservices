using System.Text.Json;
using Catalog.Application.Interfaces.Messaging;
using Catalog.Infrastructure.Persistence;
using Catalog.Infrastructure.Persistence.Entities;
using Ecommerce.Contracts;

namespace Catalog.Infrastructure.Messaging;

public sealed class OutboxWriter : IOutboxWriter
{
    private readonly CatalogDbContext _context;

    public OutboxWriter(CatalogDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync<T>(
        T message,
        CancellationToken cancellationToken = default) where T : IMessage
    {
        if (message.MessageId == Guid.Empty)
        {
            throw new ArgumentException(
                "MessageId cannot be empty.");
        }

        var outboxMessage = new OutboxMessage
        {
            Id = message.MessageId,
            Type = typeof(T).Name,
            Payload = JsonSerializer.Serialize(message),
            CorrelationId = message.CorrelationId,
            OccurredAt = DateTimeOffset.UtcNow
        };

        await _context.OutboxMessages.AddAsync(
            outboxMessage,
            cancellationToken);
    }
}