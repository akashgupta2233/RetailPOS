namespace RetailPOS.Shared.Messaging.RabbitMq;

public sealed class RabbitMQSettings
{
    public string HostName { get; init; } = string.Empty;
    public string UserName { get; init; } = string.Empty;
    public string Password { get; init; } = string.Empty;
    public int Port { get; init; } = 5672;
    public string Exchange { get; init; } = "retailpos.events";
}
