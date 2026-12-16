using Cortex.Mediator.Commands;
using SellWise.Application.Common.Exceptions;
using SellWise.Application.Common.Interfaces;
using SellWise.Application.Common.Models;
using SellWise.Domain.Alerts;
using SellWise.Domain.Entities;

namespace SellWise.Application.Features.Alerts.Commands;

/// <summary>
/// Derives low-stock alerts from current stock levels. Run when the Alerts page is opened.
/// </summary>
public sealed record SyncInventoryAlertsCommand(Guid StoreId) : ICommand<Result>;

public sealed class SyncInventoryAlertsCommandHandler
    : ICommandHandler<SyncInventoryAlertsCommand, Result>
{
    private readonly IUnitOfWork _uow;

    public SyncInventoryAlertsCommandHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<Result> HandleAsync(
        SyncInventoryAlertsCommand command,
        CancellationToken cancellationToken)
    {
        // 1. Remove alerts for healthy/inactive products and legacy resolved alerts.
        var healthyOrInactiveProductIds = await _uow.Products.GetHealthyOrInactiveProductIdsAsync(
            command.StoreId, cancellationToken);

        var alertsToRemove = await _uow.Alerts.GetAlertsForRemovalAsync(
            command.StoreId, healthyOrInactiveProductIds, cancellationToken);

        var hasChanges = alertsToRemove.Count > 0;
        if (hasChanges)
            _uow.Alerts.RemoveRange(alertsToRemove);

        // 2. Find active products at or below their threshold.
        var lowStockProducts = await _uow.Products.GetLowStockAsync(
            command.StoreId, cancellationToken);

        var existingAlerts = await _uow.Alerts.GetLowStockAlertsAsync(
            command.StoreId, cancellationToken);

        var existingByProduct = existingAlerts.ToDictionary(a => a.ProductId);

        foreach (var product in lowStockProducts)
        {
            var expectedMessage = product.StockQuantity == 0
                ? $"Out of stock. Currently at zero units — threshold is {product.LowStockThreshold}."
                : $"Only {product.StockQuantity} unit{(product.StockQuantity == 1 ? "" : "s")} left — threshold is {product.LowStockThreshold}.";
            var expectedSeverity = product.StockQuantity == 0 ? "Critical" : "Warning";

            if (existingByProduct.TryGetValue(product.Id, out var existing))
            {
                if (existing.Message != expectedMessage || existing.Severity != expectedSeverity)
                {
                    existing.Message = expectedMessage;
                    existing.Severity = expectedSeverity;
                    hasChanges = true;
                }
                continue;
            }

            _uow.Alerts.Add(new InventoryAlert
            {
                StoreId = command.StoreId,
                ProductId = product.Id,
                Type = AlertTypes.LowStock,
                Message = expectedMessage,
                Severity = expectedSeverity,
                IsRead = false,
                CreatedAt = DateTime.UtcNow
            });
            hasChanges = true;
        }

        if (!hasChanges)
            return Result.Success();

        try
        {
            await _uow.SaveChangesAsync(cancellationToken);
        }
        catch (PersistenceException)
        {
            // Two scans ran at once (e.g. two tabs) and the other inserted the same alert;
            // the unique index (StoreId, ProductId, Type) rejected the duplicate.
            _uow.ClearChanges();
        }

        return Result.Success();
    }
}
