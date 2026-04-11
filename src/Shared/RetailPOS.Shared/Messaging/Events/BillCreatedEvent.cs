using System;
using System.Collections.Generic;

namespace RetailPOS.Shared.Messaging.Events;

public sealed class BillCreatedEvent : IntegrationEvent
{
    public int BillId { get; init; }
    public int StoreId { get; init; }
    public int CashierUserId { get; init; }
    public string? BillNumber { get; init; }
    public decimal TotalAmount { get; init; }
    public IReadOnlyCollection<BillLineItem> Items { get; init; } = Array.Empty<BillLineItem>();

    public sealed record BillLineItem(int ProductId, decimal Qty);
}
