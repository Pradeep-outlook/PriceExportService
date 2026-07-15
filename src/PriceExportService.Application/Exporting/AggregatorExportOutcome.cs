namespace PriceExportService.Application.Exporting;

public sealed class AggregatorExportOutcome
{
    public required string AggregatorName { get; init; }
    public bool Succeeded { get; init; }
    public string? StagingPath { get; init; }
    public string? ErrorMessage { get; init; }
    public long ElapsedMs { get; init; }
}
