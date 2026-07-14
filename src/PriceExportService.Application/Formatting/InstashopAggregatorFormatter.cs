using System.Globalization;
using PriceExportService.Domain;

namespace PriceExportService.Application.Formatting;

public sealed class InstashopAggregatorFormatter : IAggregatorFormatter
{
    public string AggregatorName => "Instashop";

    public FormattedExport Format(string siteId, IReadOnlyList<PriceRow> rows)
    {
        var headers = new[]
        {
            "SiteNo",
            "InternalPLU",
            "InternationalBarcode",
            "ProductDescription",
            "RSP",
            "OriginalPrice",
            "StockIndicator"
        };

        var data = rows.Select(r => (IReadOnlyList<string>)new[]
        {
            r.FillStnId ?? "",
            r.PosSrl ?? "",
            r.BarCode ?? "",
            r.PosDescr ?? "",
            FormatPrice(r.PluPrice),
            "", // OriginalPrice — not in legacy CreateMap; fill when rule known
            StockIndicator(r.StockUnits) // POC stand-in for IS_ACTIVE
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

    private static string StockIndicator(decimal? stockUnits) =>
        stockUnits is > 0 ? "1" : "0";
}