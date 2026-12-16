namespace SellWise.Domain.Orders;

/// <summary>Order channel values stored in <c>Order.OrderType</c>.</summary>
public static class OrderType {
    public const string Offline = "offline";
    public const string Online = "online";

    public static bool IsWalkIn(string? orderType) =>
        string.IsNullOrEmpty(orderType) || orderType.Equals(Offline, StringComparison.OrdinalIgnoreCase);
}
