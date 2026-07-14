using PriceExportService.Domain;

namespace PriceExportService.Application.Formatting;

public interface IAggregatorFormatter
{
    string AggregatorName { get; }

    FormattedExport Format(string siteId, IReadOnlyList<PriceRow> rows);
}