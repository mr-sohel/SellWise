namespace SellWise.Application.Features.Dashboard;

/// <summary>
/// The range value ends up in inline JavaScript, so only known values are allowed.
/// </summary>
public static class DashboardRange
{
    public static readonly IReadOnlyList<string> Allowed = new[] { "7d", "15d", "30d", "90d", "1y" };

    public static string Normalize(string? range) =>
        range != null && Allowed.Contains(range) ? range : "30d";
}
