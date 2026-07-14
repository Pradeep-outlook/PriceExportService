using System.Globalization;
using PriceExportService.Domain;

namespace PriceExportService.Application.Formatting;

public sealed class TalabatAggregatorFormatter : IAggregatorFormatter
{
    public string AggregatorName => "Talabat";

    public FormattedExport Format(string siteId, IReadOnlyList<PriceRow> rows)
    {
        var headers = new[] { "sku", "barcode", "price", "active" };

        var data = rows.Select(r => (IReadOnlyList<string>)new[]
        {
            r.PosSrl ?? "",
            r.BarCode ?? "",
            FormatPrice(r.PluPrice),
            IsActive(r.StockUnits)
        }).ToList();

        return new FormattedExport
        {
            AggregatorName = AggregatorName,
            SiteId = siteId,
            Headers = headers,
            Rows = data
        };
    }

    private static string FormatPrice(decimal? price) =>
        price?.ToString("0.####", CultureInfo.InvariantCulture) ?? "";

    private static string IsActive(decimal? stockUnits) =>
        stockUnits is > 0 ? "1" : "0";
}