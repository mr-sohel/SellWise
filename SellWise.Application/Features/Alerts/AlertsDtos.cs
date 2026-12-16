namespace SellWise.Application.Features.Alerts;

public sealed record AlertDto(
    Guid Id,
    Guid ProductId,
    string ProductName,
    string Type,
    string Message,
    string Severity,
    bool IsRead,
    DateTime CreatedAt);
