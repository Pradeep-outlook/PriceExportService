namespace PriceExportService.Application.Exporting;

public sealed class ExportRunResult
{
    public required string RunId { get; init; }
    public required string SiteId { get; init; }
    public required int SourceRowCount { get; init; }
    public required IReadOnlyList<string> WrittenFilePaths { get; init; }
    public required IReadOnlyList<AggregatorExportOutcome> Outcomes { get; init; }
    public long ElapsedMs { get; init; }

    public bool Succeeded => Outcomes.Count > 0 && Outcomes.All(o => o.Succeeded);
    public int SuccessCount => Outcomes.Count(o => o.Succeeded);
    public int FailureCount => Outcomes.Count(o => !o.Succeeded);
}
