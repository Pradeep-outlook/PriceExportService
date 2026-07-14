namespace PriceExportService.Application.Formatting;

public interface ICsvFileWriter
{
    /// <summary>Writes CSV and returns the full file path.</summary>
    Task<string> WriteAsync(
        FormattedExport export,
        string outputDirectory,
        CancellationToken cancellationToken = default);
}