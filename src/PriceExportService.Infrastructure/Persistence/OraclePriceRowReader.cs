using Dapper;
using Microsoft.Extensions.Options;
using Oracle.ManagedDataAccess.Client;
using PriceExportService.Application.Abstractions;
using PriceExportService.Domain;

namespace PriceExportService.Infrastructure.Persistence;

public sealed class OraclePriceRowReader(IOptions<OracleOptions> options) : IPriceRowReader
{
    // Aliases map Oracle columns → PriceRow properties for Dapper
    private const string Sql = """
        SELECT
            fill_stn_id   AS FillStnId,
            fill_stn_name AS FillStnName,
            pos_srl       AS PosSrl,
            pos_descr     AS PosDescr,
            stock_units   AS StockUnits,
            bar_code      AS BarCode,
            plu_price     AS PluPrice
        FROM price_export_rows
        WHERE fill_stn_id = :siteId
        """;

    public async Task<IReadOnlyList<PriceRow>> GetBySiteAsync(
        string siteId,
        CancellationToken cancellationToken = default)
    {
        var connectionString = options.Value.ConnectionString;
        await using var connection = new OracleConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        var rows = await connection.QueryAsync<PriceRow>(
            new CommandDefinition(Sql, new { siteId }, cancellationToken: cancellationToken));

        return rows.ToList();
    }
}