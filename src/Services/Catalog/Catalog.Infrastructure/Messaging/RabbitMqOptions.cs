namespace Catalog.Infrastructure.Messaging;

public sealed class RabbitMqOptions
{
    // Connection settings
    public string HostName { get; set; } = "localhost";

    public int Port { get; set; } = 5672;

    public string UserName { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;

    // Main exchange and queue
    public string ExchangeName { get; set; } = "ecommerce.events";

    public string OrderPlacedQueue { get; set; } = "catalog.order-placed";

    public string OrderPlacedRoutingKey { get; set; } = "order.placed";

    // Dead-letter configuration
    public string DeadLetterExchange { get; set; } = "ecommerce.dlx";

    public string OrderPlacedDeadLetterQueue { get; set; }  = "catalog.order-placed.dlq";

    public string OrderPlacedDeadLetterRoutingKey { get; set; } = "catalog.order-placed.dead";
}