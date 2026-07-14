namespace PriceExportService.Application.Exporting;

public interface IExportRunner
{
    Task<ExportRunResult> RunAsync(
        string siteId,
        string outputDirectory,
        CancellationToken cancellationToken = default);
}