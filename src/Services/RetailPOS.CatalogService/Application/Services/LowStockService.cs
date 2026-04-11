using System;
using Microsoft.Extensions.Logging;
using RetailPOS.CatalogService.Application.Interfaces;
using RetailPOS.Shared.Messaging.Events;

namespace RetailPOS.CatalogService.Application.Services;

internal sealed class LowStockService(IProductRepository repository, ILogger<LowStockService> logger) : ILowStockService
{
    private readonly IProductRepository _repository = repository;
    private readonly ILogger<LowStockService> _logger = logger;

    public async Task HandleLowStockAsync(LowStockTriggeredEvent lowStockEvent, CancellationToken cancellationToken = default)
    {
        var product = await _repository.GetByExternalIdAsync(lowStockEvent.ProductId, cancellationToken);
        if (product is null)
        {
            _logger.LogWarning("Low-stock event arrived for unknown product GUID {ProductGuid}.", lowStockEvent.ProductId);
            return;
        }

        if (product.IsLowStockAlerted)
        {
            _logger.LogDebug("Product {ProductId} already flagged as low stock; skipping.", product.ProductId);
            return;
        }

        product.IsLowStockAlerted = true;
        product.UpdatedAt = DateTime.UtcNow;
        await _repository.UpdateAsync(product, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);
        _logger.LogInformation(
            "Marked product {ProductId} ({ProductName}) as low stock (current quantity {Quantity}, threshold {Threshold}).",
            product.ProductId,
            product.ProductName,
            lowStockEvent.CurrentQuantity,
            lowStockEvent.Threshold);
    }
}
