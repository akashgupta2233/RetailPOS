using RetailPOS.Shared.Messaging.Events;

namespace RetailPOS.CatalogService.Application.Interfaces;

public interface ILowStockService
{
    Task HandleLowStockAsync(LowStockTriggeredEvent lowStockEvent, CancellationToken cancellationToken = default);
}
