namespace PriceExportService.Application.Exporting;

public sealed class ExportRunResult
{
    public required string SiteId { get; init; }
    public required int SourceRowCount { get; init; }
    public required IReadOnlyList<string> WrittenFilePaths { get; init; }
}