using System;
using System.Threading;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace RetailPOS.Shared.Messaging.RabbitMq;

internal sealed class RabbitMQConnectionManager : IRabbitMQConnectionManager
{
    private readonly RabbitMQSettings _settings;
    private readonly ILogger<RabbitMQConnectionManager> _logger;
    private readonly object _lock = new();
    private IConnection? _connection;

    public RabbitMQConnectionManager(IOptions<RabbitMQSettings> settings, ILogger<RabbitMQConnectionManager> logger)
    {
        _settings = settings.Value;
        _logger = logger;
    }

    public global::RabbitMQ.Client.IChannel CreateChannel()
    {
        EnsureConnected();
        if (_connection is null)
        {
            throw new InvalidOperationException("RabbitMQ connection could not be established.");
        }

        return _connection.CreateChannelAsync().GetAwaiter().GetResult();
    }

    public void Dispose()
    {
        lock (_lock)
        {
            if (_connection is not null)
            {
                if (_connection.IsOpen)
                {
                    _connection.CloseAsync().GetAwaiter().GetResult();
                }

                _connection.Dispose();
                _connection = null;
            }
        }
    }

    private void EnsureConnected()
    {
        if (_connection is not null && _connection.IsOpen)
        {
            return;
        }

        lock (_lock)
        {
            if (_connection is not null && _connection.IsOpen)
            {
                return;
            }

            var factory = new ConnectionFactory
            {
                HostName = _settings.HostName,
                UserName = _settings.UserName,
                Password = _settings.Password,
                Port = _settings.Port
            };

            const int maxAttempts = 5;
            const int baseDelayMs = 1000;
            Exception? lastException = null;

            for (var attempt = 1; attempt <= maxAttempts; attempt++)
            {
                try
                {
                    _connection?.Dispose();
                    _connection = factory.CreateConnectionAsync().GetAwaiter().GetResult();
                    _logger.LogInformation("RabbitMQ connection opened on attempt {Attempt}.", attempt);
                    return;
                }
                catch (Exception ex)
                {
                    lastException = ex;
                    var delay = TimeSpan.FromMilliseconds(baseDelayMs * attempt);
                    _logger.LogWarning(ex, "Unable to connect to RabbitMQ (attempt {Attempt}). Retrying in {Delay}.", attempt, delay);
                    Thread.Sleep(delay);
                }
            }

            throw new InvalidOperationException("Could not create a RabbitMQ connection.", lastException);
        }
    }
}
