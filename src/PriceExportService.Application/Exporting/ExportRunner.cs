using PriceExportService.Application.Abstractions;
using PriceExportService.Application.Formatting;

namespace PriceExportService.Application.Exporting;

public sealed class ExportRunner(
    IPriceRowReader priceRowReader,
    IEnumerable<IAggregatorFormatter> formatters,
    ICsvFileWriter csvFileWriter) : IExportRunner
{
    public async Task<ExportRunResult> RunAsync(
        string siteId,
        string outputDirectory,
        CancellationToken cancellationToken = default)
    {
        if (!Path.IsPathRooted(outputDirectory))
        {
            outputDirectory = Path.GetFullPath(outputDirectory);
        }

        var rows = await priceRowReader.GetBySiteAsync(siteId, cancellationToken);
        var written = new List<string>();

        foreach (var formatter in formatters)
        {
            var export = formatter.Format(siteId, rows);
            var path = await csvFileWriter.WriteAsync(export, outputDirectory, cancellationToken);
            written.Add(path);
        }

        return new ExportRunResult
        {
            SiteId = siteId,
            SourceRowCount = rows.Count,
            WrittenFilePaths = written
        };
    }
}