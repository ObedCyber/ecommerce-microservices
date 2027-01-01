using System.Text.Json;
using Ecommerce.Contracts.Events.Orders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Catalog.Application.DTOs.Reservations;
using Catalog.Application.Interfaces.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Catalog.Infrastructure.Messaging.Consumers;

public sealed class OrderPlacedConsumer : BackgroundService
{
    private readonly RabbitMqConnection _rabbitMqConnection;
    private readonly RabbitMqOptions _options;
    private readonly ILogger<OrderPlacedConsumer> _logger;
    private readonly IServiceScopeFactory _scopeFactory;
    public OrderPlacedConsumer(
        RabbitMqConnection rabbitMqConnection,
        IOptions<RabbitMqOptions> options,
        ILogger<OrderPlacedConsumer> logger,
        IServiceScopeFactory scopeFactory)
    {
        _rabbitMqConnection = rabbitMqConnection;
        _options = options.Value;
        _logger = logger;
        _scopeFactory = scopeFactory;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var connection = await _rabbitMqConnection.GetConnectionAsync();

        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);

        await channel.BasicQosAsync(
            prefetchSize: 0,
            prefetchCount: 10,
            global: false,
            cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);

        consumer.ReceivedAsync += async (_, args) =>
        {
            try
            {
                var json = System.Text.Encoding.UTF8.GetString(args.Body.ToArray());

                var message = JsonSerializer.Deserialize<OrderPlaced>(json,
                        new JsonSerializerOptions
                        {
                            PropertyNameCaseInsensitive = true
                        });

                if (message is null)
                {
                    throw new JsonException("OrderPlaced message is null.");
                }
                if (message.OrderId == Guid.Empty)
                {
                    throw new JsonException("OrderID is missing!");
                }
                if (message.Items is null)
                {
                    throw new JsonException(
                        "OrderPlaced message must contain items.");
                }

                await using var scope = _scopeFactory.CreateAsyncScope();
                var reservationService = scope.ServiceProvider.GetRequiredService<IReservationService>();

                var reservationItems = message.Items
                    .Select(item => new ReservationItemRequest(
                        item.ProductId,
                        item.Quantity))
                    .ToList();
                // Ask the service to reserve the products.
                var result = await reservationService.ReserveAsync(
                    message.OrderId,
                    reservationItems,
                    message.CorrelationId,
                    stoppingToken);

                // Log the outcome.
                if (result.AlreadyProcessed)
                {
                    _logger.LogInformation(
                        "Order {OrderId} was already processed.",
                        message.OrderId);
                }
                else if (result.Succeeded)
                {
                    _logger.LogInformation(
                        "Stock reserved successfully for Order {OrderId}.",
                        message.OrderId);
                }
                else
                {
                    _logger.LogWarning(
                        "Stock reservation failed for Order {OrderId}. Unavailable products: {Products}",
                        message.OrderId,
                        string.Join(", ", result.UnavailableProductIds));
                }

                // Message processed successfully.
                await channel.BasicAckAsync(
                    deliveryTag: args.DeliveryTag,
                    multiple: false,
                    cancellationToken: stoppingToken);
            }
            catch (Exception ex) when (ex is JsonException || ex is ArgumentException)
            {
                _logger.LogError(
                    ex,
                    "Invalid OrderPlaced message. Sending to DLQ.");

                await channel.BasicRejectAsync(
                    deliveryTag: args.DeliveryTag,
                    requeue: false,
                    cancellationToken: stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing OrderPlaced message.");

                // For now, dead-letter unexpected failures too.
                // We'll add delayed retries later.
                await channel.BasicRejectAsync(
                    deliveryTag: args.DeliveryTag,
                    requeue: false,
                    cancellationToken: stoppingToken);
            }
        };

        await channel.BasicConsumeAsync(
            queue: _options.OrderPlacedQueue,
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken);

        _logger.LogInformation(
            "OrderPlacedConsumer is listening on {Queue}",
            _options.OrderPlacedQueue);

        await Task.Delay(Timeout.Infinite, stoppingToken);
    }
}