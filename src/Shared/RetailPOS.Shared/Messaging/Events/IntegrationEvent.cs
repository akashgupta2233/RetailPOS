namespace RetailPOS.Shared.Messaging.Events;

public abstract class IntegrationEvent
{
    public Guid CorrelationId { get; init; } = Guid.NewGuid();
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
}
