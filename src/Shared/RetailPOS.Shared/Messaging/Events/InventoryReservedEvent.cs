namespace RetailPOS.Shared.Messaging.Events;

public sealed class InventoryReservedEvent : IntegrationEvent
{
    public Guid ProductId { get; init; }
    public int ReservedQuantity { get; init; }
    public Guid ReservationId { get; init; }
}
