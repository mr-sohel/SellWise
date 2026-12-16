using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SellWise.Application.Common.Interfaces;
using SellWise.Application.Features.Reports;
using SellWise.Domain.Orders;

namespace SellWise.Infrastructure.Persistence;

/// <summary>
/// Report totals read with plain ADO.NET instead of EF Core: a read-only aggregate with no
/// change tracking, so one parameterized query is the cheapest correct shape. Every value is a
/// typed parameter — nothing is concatenated into the SQL.
/// </summary>
public sealed class AdoNetSalesReportReader : ISalesReportReader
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
    private readonly ILogger<AdoNetSalesReportReader> _logger;

    public AdoNetSalesReportReader(
        IConfiguration configuration,
        ILogger<AdoNetSalesReportReader> logger)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection is not configured.");
        _logger = logger;
    }

    public async Task<SalesSummaryDto> GetSummaryAsync(
        Guid storeId,
        DateTime since,
        CancellationToken cancellationToken = default)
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
            return new SalesSummaryDto(0, 0m);

        var summary = new SalesSummaryDto(reader.GetInt32(0), reader.GetDecimal(1));
        _logger.LogDebug(
            "Sales summary for store {StoreId} since {Since:o}: {TotalOrders} orders, {TotalRevenue}",
            storeId, since, summary.TotalOrders, summary.TotalRevenue);
        return summary;
    }
}
