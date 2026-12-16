using SellWise.Application.Features.Customers;
using SellWise.Application.Features.Products;

namespace SellWise.Application.Features.Orders;

public sealed record OrderListItemDto(
    Guid Id,
    string OrderNumber,
    string? CustomerName,
    string? CustomerPhone,
    DateTime OrderDate,
    decimal Total,
    string Status,
    string OrderType,
    string? SalespersonName);

public sealed record OrderDetailsDto(
    Guid Id,
    string OrderNumber,
    string Status,
    string OrderType,
    string? SalespersonName,
    DateTime OrderDate,
    decimal Total,
    decimal DeliveryCharge,
    decimal Discount,
    string? Notes,
    string? CustomerName,
    string? CustomerPhone,
    string? CustomerEmail,
    string? CustomerAddress,
    string StoreName,
    string Currency,
    IReadOnlyList<OrderDetailItemDto> Items);

public sealed record OrderDetailItemDto(
    string ProductName,
    int Quantity,
    decimal UnitPrice,
    decimal LineTotal);

public sealed record OrderFormDataDto(
    IReadOnlyList<ProductOptionDto> Products,
    IReadOnlyList<CustomerOptionDto> Customers);

public sealed record DashboardKpisDto(decimal TodayRevenue, int TodayOrdersCount, int PendingOrdersCount);

public sealed record OrderLineInput(Guid ProductId, int Quantity);

public sealed record NewCustomerInput(string Name, string? Phone, string? Address);
