namespace SellWise.Application.Features.Customers;

public sealed record CustomerListItemDto(
    Guid Id,
    string Name,
    string? Phone,
    string? Email,
    int TotalOrders,
    decimal TotalSpent,
    DateTime? LastOrderDate);

public sealed record CustomerEditDto(
    Guid Id,
    string Name,
    string? Phone,
    string? Email,
    string? Address);

public sealed record CustomerOptionDto(Guid Id, string Name, string? Phone);

public sealed record CustomerDetailsData(
    string Name,
    string? Phone,
    string? Email,
    string? Address);
