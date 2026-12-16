using SellWise.Application.Common.Models;
using SellWise.Application.Features.Orders;
using SellWise.Application.Features.Reports;
using SellWise.Domain.Contracts;
using SellWise.Domain.Entities;

namespace SellWise.Application.Contracts.Repositories;

public interface IOrderRepository : IRepository<Order, Guid> {
    Task<Guid?> FindIdByKeyAsync(
        Guid storeId,
        Guid idempotencyKey,
        CancellationToken cancellationToken = default);

    Task<Order?> GetWithItemsAsync(
        Guid storeId,
        Guid orderId,
        CancellationToken cancellationToken = default);

    Task<bool> TryChangeStatusAsync(
        Guid storeId,
        Guid orderId,
        string expectedStatus,
        string newStatus,
        CancellationToken cancellationToken = default);

    Task<PagedResult<OrderListItemDto>> GetPagedAsync(
        Guid storeId,
        string? search,
        string? status,
        string? dateRange,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<OrderDetailsDto?> GetDetailsAsync(
        Guid storeId,
        Guid orderId,
        CancellationToken cancellationToken = default);

    Task<DashboardKpisDto> GetKpisAsync(Guid storeId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SalesReportOrderDto>> GetRecentForReportAsync(
        Guid storeId,
        DateTime since,
        int take,
        CancellationToken cancellationToken = default);
}
