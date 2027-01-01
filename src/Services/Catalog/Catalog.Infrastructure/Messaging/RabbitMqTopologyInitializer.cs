using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace Catalog.Infrastructure.Messaging;

public sealed class RabbitMqTopologyInitializer
{
    private readonly RabbitMqConnection _rabbitMqConnection;
    private readonly RabbitMqOptions _options;

    public RabbitMqTopologyInitializer(RabbitMqConnection rabbitMqConnection, IOptions<RabbitMqOptions> options)
    {
        _rabbitMqConnection = rabbitMqConnection;
        _options = options.Value;
    }

    public async Task InitializeAsync()
{
    var connection =
        await _rabbitMqConnection.GetConnectionAsync();

    await using var channel =
        await connection.CreateChannelAsync();

    // 1. Create the main event exchange.
    await channel.ExchangeDeclareAsync(
        exchange: _options.ExchangeName,
        type: ExchangeType.Topic,
        durable: true);

    // 2. Create the dead-letter exchange.
    await channel.ExchangeDeclareAsync(
        exchange: _options.DeadLetterExchange,
        type: ExchangeType.Direct,
        durable: true);

    // 3. Create the dead-letter queue.
    await channel.QueueDeclareAsync(
        queue: _options.OrderPlacedDeadLetterQueue,
        durable: true,
        exclusive: false,
        autoDelete: false);

    // 4. Bind the DLQ to the dead-letter exchange.
    await channel.QueueBindAsync(
        queue: _options.OrderPlacedDeadLetterQueue,
        exchange: _options.DeadLetterExchange,
        routingKey: _options.OrderPlacedDeadLetterRoutingKey);

    // 5. Configure dead-lettering for the main queue.
    var arguments = new Dictionary<string, object?>
    {
        ["x-dead-letter-exchange"] =
            _options.DeadLetterExchange,

        ["x-dead-letter-routing-key"] =
            _options.OrderPlacedDeadLetterRoutingKey
    };

    // 6. Create the main queue.
    await channel.QueueDeclareAsync(
        queue: _options.OrderPlacedQueue,
        durable: true,
        exclusive: false,
        autoDelete: false,
        arguments: arguments);

    // 7. Bind the main queue to the event exchange.
    await channel.QueueBindAsync(
        queue: _options.OrderPlacedQueue,
        exchange: _options.ExchangeName,
        routingKey: _options.OrderPlacedRoutingKey);
}
}