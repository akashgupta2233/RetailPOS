using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace RetailPOS.Shared.Messaging.RabbitMq;

public static class RabbitMQServiceCollectionExtensions
{
    public static IServiceCollection AddRabbitMQ(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<RabbitMQSettings>(configuration.GetSection("RabbitMQ"));
        services.AddSingleton<IRabbitMQConnectionManager, RabbitMQConnectionManager>();
        services.AddSingleton<IRabbitMQPublisher, RabbitMQPublisher>();
        return services;
    }
}
