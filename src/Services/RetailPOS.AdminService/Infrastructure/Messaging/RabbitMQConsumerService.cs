using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using RetailPOS.AdminService.Application.DTOs;
using RetailPOS.AdminService.Application.Interfaces;
using RetailPOS.Shared.Messaging.Events;
using RetailPOS.Shared.Messaging.RabbitMq;

namespace RetailPOS.AdminService.Infrastructure.Messaging;

internal sealed class RabbitMQConsumerService : BackgroundService
{
    private const string ExchangeName = "retailpos.events";
    private const string QueueName = "admin.inventory.queue";
    private const string RoutingKey = "billing.bill.created";

    private readonly IRabbitMQConnectionManager _connectionManager;
    private readonly IInventoryService _inventoryService;
    private readonly ILogger<RabbitMQConsumerService> _logger;
    private readonly JsonSerializerOptions _serializerOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private IChannel? _channel;

    public RabbitMQConsumerService(
        IRabbitMQConnectionManager connectionManager,
        IInventoryService inventoryService,
        ILogger<RabbitMQConsumerService> logger)
    {
        _connectionManager = connectionManager;
        _inventoryService = inventoryService;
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

        _logger.LogInformation("Listening for BillCreatedEvent on queue {Queue} with routing key {RoutingKey}.", QueueName, RoutingKey);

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
            var message = JsonSerializer.Deserialize<BillCreatedEvent>(args.Body.ToArray(), _serializerOptions);
            if (message is null)
            {
                _logger.LogWarning("Received empty BillCreatedEvent payload.");
                if (channel is not null)
                {
                    await channel.BasicAckAsync(args.DeliveryTag, false, CancellationToken.None);
                }
                return;
            }

            if (message.Items.Any())
            {
                var movements = message.Items.Select(x => new StockMovementDto(x.ProductId, x.Qty)).ToArray();
                await _inventoryService.DeductStockAsync(message.StoreId, movements, CancellationToken.None);
                _logger.LogInformation("Processed BillCreatedEvent {BillId} for store {StoreId} ({ItemCount} items).", message.BillId, message.StoreId, movements.Length);
            }
            else
            {
                _logger.LogInformation("BillCreatedEvent {BillId} contained no line items.", message.BillId);
            }

            if (channel is not null)
            {
                await channel.BasicAckAsync(args.DeliveryTag, false, CancellationToken.None);
            }
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Failed to deserialize BillCreatedEvent; acknowledging message.");
            if (channel is not null)
            {
                await channel.BasicAckAsync(args.DeliveryTag, false, CancellationToken.None);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing BillCreatedEvent; rejecting without requeue.");
            if (channel is not null)
            {
                await channel.BasicNackAsync(args.DeliveryTag, false, requeue: false, CancellationToken.None);
            }
        }
    }
}
