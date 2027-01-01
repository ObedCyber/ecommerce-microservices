using Catalog.Application.Interfaces.Repositories;
using Catalog.Infrastructure.Persistence;
using Catalog.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Catalog.Infrastructure.Messaging;
using Catalog.Infrastructure.Messaging.Consumers;
using Catalog.Application.Interfaces.Messaging;
using Catalog.Infrastructure.Messaging.Publishers;

namespace Catalog.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("CatalogDb") ?? throw new InvalidOperationException("Catalog database connection string is missing.");

        services.AddDbContext<CatalogDbContext>(options =>
        {
            options.UseNpgsql(connectionString);
        });       
        
        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<IInventoryRepository, InventoryRepository>();
        services.AddScoped<IReservationRepository, ReservationRepository>();
        services.AddScoped<IOutboxWriter, OutboxWriter>();

        services.Configure<RabbitMqOptions>(configuration.GetSection("RabbitMq"));

        services.AddSingleton<RabbitMqConnection>();
        services.AddSingleton<RabbitMqTopologyInitializer>();

        services.AddHostedService<OrderPlacedConsumer>();
        services.AddHostedService<OutboxPublisher>();
        return services;
    }
}