namespace RetailPOS.Shared.Messaging.Events;

public sealed class PaymentCompletedEvent : IntegrationEvent
{
    public int PaymentId { get; init; }
    public int BillId { get; init; }
    public decimal PaidAmount { get; init; }
    public string PaymentMethod { get; init; } = string.Empty;
}
