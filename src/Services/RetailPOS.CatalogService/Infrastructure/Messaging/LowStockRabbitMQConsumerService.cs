using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using RetailPOS.CatalogService.Application.Interfaces;
using RetailPOS.Shared.Messaging.Events;
using RetailPOS.Shared.Messaging.RabbitMq;

namespace RetailPOS.CatalogService.Infrastructure.Messaging;

internal sealed class LowStockRabbitMQConsumerService : BackgroundService
{
    private const string ExchangeName = "retailpos.events";
    private const string QueueName = "catalog.lowstock.queue";
    private const string RoutingKey = "inventory.low-stock.triggered";

    private readonly IRabbitMQConnectionManager _connectionManager;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<LowStockRabbitMQConsumerService> _logger;
    private readonly JsonSerializerOptions _serializerOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private IChannel? _channel;

    public LowStockRabbitMQConsumerService(
        IRabbitMQConnectionManager connectionManager,
        IServiceScopeFactory scopeFactory,
        ILogger<LowStockRabbitMQConsumerService> logger)
    {
        _connectionManager = connectionManager;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _channel = _connectionManager.CreateChannel();
        await _channel.ExchangeDeclareAsync(
            ExchangeName,
            ExchangeType.Topic,
            durable: true,
            autoDelete: false,
            arguments: null,
            passive: false,
            noWait: false,
            cancellationToken: stoppingToken);
        await _channel.QueueDeclareAsync(
            QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            passive: false,
            noWait: false,
            cancellationToken: stoppingToken);
        await _channel.QueueBindAsync(QueueName, ExchangeName, RoutingKey, null, noWait: false, cancellationToken: stoppingToken);
        await _channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false, cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(_channel);
        consumer.ReceivedAsync += HandleMessageAsync;
        await _channel.BasicConsumeAsync(QueueName, autoAck: false, consumer, stoppingToken);

        _logger.LogInformation("Listening for LowStockTriggeredEvent on queue {Queue} with routing key {RoutingKey}.", QueueName, RoutingKey);

        try
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
        finally
        {
            consumer.ReceivedAsync -= HandleMessageAsync;
            if (_channel is not null)
            {
                await _channel.CloseAsync(0, string.Empty, true, CancellationToken.None);
                _channel.Dispose();
                _channel = null;
            }
        }
    }

    private async Task HandleMessageAsync(object? _, BasicDeliverEventArgs args)
    {
        var channel = _channel;
        try
        {
            var message = JsonSerializer.Deserialize<LowStockTriggeredEvent>(args.Body.ToArray(), _serializerOptions);
            if (message is null)
            {
                _logger.LogWarning("Received empty LowStockTriggeredEvent payload.");
                if (channel is not null)
                {
                    await channel.BasicAckAsync(args.DeliveryTag, false, CancellationToken.None);
                }
                return;
            }

            using var scope = _scopeFactory.CreateScope();
            var lowStockService = scope.ServiceProvider.GetRequiredService<ILowStockService>();
            await lowStockService.HandleLowStockAsync(message, CancellationToken.None);
            if (channel is not null)
            {
                await channel.BasicAckAsync(args.DeliveryTag, false, CancellationToken.None);
            }
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Failed to deserialize LowStockTriggeredEvent; acknowledging message.");
            if (channel is not null)
            {
                await channel.BasicAckAsync(args.DeliveryTag, false, CancellationToken.None);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing LowStockTriggeredEvent; rejecting without requeue.");
            if (channel is not null)
            {
                await channel.BasicNackAsync(args.DeliveryTag, false, requeue: false, CancellationToken.None);
            }
        }
    }
}
