using System;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;

namespace RetailPOS.Shared.Messaging.RabbitMq;

internal sealed class RabbitMQPublisher : IRabbitMQPublisher
{
    private readonly IRabbitMQConnectionManager _connectionManager;
    private readonly ILogger<RabbitMQPublisher> _logger;
    private readonly JsonSerializerOptions _serializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public RabbitMQPublisher(
        IRabbitMQConnectionManager connectionManager,
        ILogger<RabbitMQPublisher> logger)
    {
        _connectionManager = connectionManager;
        _logger = logger;
    }

    public void Publish<T>(
        string exchange,
        string routingKey,
        T message,
        Action<IBasicProperties>? configureProperties = null)
    {
        if (string.IsNullOrWhiteSpace(exchange))
        {
            throw new ArgumentException("Exchange must be provided.", nameof(exchange));
        }

        if (string.IsNullOrWhiteSpace(routingKey))
        {
            throw new ArgumentException("Routing key must be provided.", nameof(routingKey));
        }

        using var channel = _connectionManager.CreateChannel();
        channel.ExchangeDeclareAsync(
                exchange,
                ExchangeType.Topic,
                durable: true,
                autoDelete: false,
                arguments: null,
                passive: false,
                noWait: false,
                CancellationToken.None)
            .GetAwaiter()
            .GetResult();

        var body = JsonSerializer.SerializeToUtf8Bytes(message!, _serializerOptions);
        var properties = new BasicProperties
        {
            Persistent = true
        };
        configureProperties?.Invoke(properties);

        channel.BasicPublishAsync(exchange, routingKey, mandatory: true, properties, body, CancellationToken.None)
            .GetAwaiter()
            .GetResult();
        _logger.LogInformation("Published message to exchange {Exchange} with routing key {RoutingKey}.", exchange, routingKey);
    }
}
