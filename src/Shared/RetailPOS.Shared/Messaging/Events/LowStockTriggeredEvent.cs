namespace RetailPOS.Shared.Messaging.Events;

public sealed class LowStockTriggeredEvent : IntegrationEvent
{
    public Guid ProductId { get; init; }
    public string ProductName { get; init; } = string.Empty;
    public int CurrentQuantity { get; init; }
    public int Threshold { get; init; }
}
