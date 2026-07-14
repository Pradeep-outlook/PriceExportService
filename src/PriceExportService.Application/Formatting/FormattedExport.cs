namespace PriceExportService.Application.Formatting;

public sealed class FormattedExport
{
    public required string AggregatorName { get; init; }
    public required string SiteId { get; init; }
    public required IReadOnlyList<string> Headers { get; init; }
    public required IReadOnlyList<IReadOnlyList<string>> Rows { get; init; }
}