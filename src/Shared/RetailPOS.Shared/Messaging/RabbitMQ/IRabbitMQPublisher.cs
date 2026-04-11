using RabbitMQ.Client;

namespace RetailPOS.Shared.Messaging.RabbitMq;

public interface IRabbitMQPublisher
{
    void Publish<T>(
        string exchange,
        string routingKey,
        T message,
        Action<IBasicProperties>? configureProperties = null);
}
