namespace RetailPOS.Shared.Messaging.RabbitMq;

public interface IRabbitMQConnectionManager : IDisposable
{
    global::RabbitMQ.Client.IChannel CreateChannel();
}
