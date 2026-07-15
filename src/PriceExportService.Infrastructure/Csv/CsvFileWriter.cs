using System.Text;
using PriceExportService.Application.Formatting;

namespace PriceExportService.Infrastructure.Csv;

public sealed class CsvFileWriter : ICsvFileWriter
{
    public async Task<string> WriteAsync(
        FormattedExport export,
        string outputDirectory,
        CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(outputDirectory);

        //var fileName =
        //    $"{export.AggregatorName}_{export.SiteId}_{DateTime.UtcNow:yyyyMMddHHmmss}.csv";

        var fileName =
            $"{export.AggregatorName}_{export.SiteId}.csv";
            
        var path = Path.Combine(outputDirectory, fileName);

        var sb = new StringBuilder();
        sb.AppendLine(string.Join(",", export.Headers.Select(Escape)));

        foreach (var row in export.Rows)
        {
            cancellationToken.ThrowIfCancellationRequested();
            sb.AppendLine(string.Join(",", row.Select(Escape)));
        }

        await File.WriteAllTextAsync(path, sb.ToString(), Encoding.UTF8, cancellationToken);
        return path;
    }

    private static string Escape(string value)
    {
        if (value.Contains('"') || value.Contains(',') || value.Contains('\n') || value.Contains('\r'))
        {
            return $"\"{value.Replace("\"", "\"\"")}\"";
        }

        return value;
    }
}