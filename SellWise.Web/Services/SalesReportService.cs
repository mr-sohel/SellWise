using System.Data;
using Microsoft.Data.SqlClient;
using SellWise.Web.Models;

namespace SellWise.Web.Services;

/// <summary>
/// Report totals read with plain ADO.NET (<see cref="SqlConnection"/>/<see cref="SqlCommand"/>)
/// instead of EF Core: this is a read-only aggregate with no change tracking, so a single
/// parameterized query is the cheapest correct shape. Writes and transactional paths stay on
/// EF Core. Every value is sent as a typed parameter — nothing is concatenated into the SQL.
/// </summary>
public sealed class SalesReportService : ISalesReportService
{
    private const string SummarySql = """
        SELECT COUNT(*) AS TotalOrders,
               COALESCE(SUM(Total), 0) AS TotalRevenue
        FROM Orders
        WHERE StoreId = @storeId
          AND OrderDate >= @since
          AND Status NOT IN (@cancelled, @returned);
        """;

    private readonly string _connectionString;
    private readonly ILogger<SalesReportService> _logger;

    public SalesReportService(IConfiguration configuration, ILogger<SalesReportService> logger)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection is not configured.");
        _logger = logger;
    }

    public async Task<SalesSummary> GetSummaryAsync(Guid storeId, DateTime since, CancellationToken cancellationToken = default)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(SummarySql, connection);
        command.Parameters.Add(new SqlParameter("@storeId", SqlDbType.UniqueIdentifier) { Value = storeId });
        command.Parameters.Add(new SqlParameter("@since", SqlDbType.DateTime2) { Value = since });
        command.Parameters.Add(new SqlParameter("@cancelled", SqlDbType.NVarChar, 50) { Value = OrderStatus.Cancelled });
        command.Parameters.Add(new SqlParameter("@returned", SqlDbType.NVarChar, 50) { Value = OrderStatus.Returned });

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
            return new SalesSummary(0, 0m);

        var summary = new SalesSummary(reader.GetInt32(0), reader.GetDecimal(1));
        _logger.LogDebug(
            "Sales summary for store {StoreId} since {Since:o}: {TotalOrders} orders, {TotalRevenue}",
            storeId, since, summary.TotalOrders, summary.TotalRevenue);
        return summary;
    }
}
