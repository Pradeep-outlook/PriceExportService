using Microsoft.Extensions.Options;
using PriceExportService.Application.Abstractions;
using PriceExportService.Application.Formatting;

namespace PriceExportService.Application.Exporting;

public sealed class ExportRunner(
    IPriceRowReader priceRowReader,
    IEnumerable<IAggregatorFormatter> formatters,
    ICsvFileWriter csvFileWriter,
    ISharePointFileUploader sharePointFileUploader,
    IExportBackupStore backupStore,
    IOptions<ExportFolderOptions> folderOptions
    ) : IExportRunner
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
        var folders = folderOptions.Value;
        foreach (var formatter in formatters)
        {
            var export = formatter.Format(siteId, rows);
            var path = await csvFileWriter.WriteAsync(export, outputDirectory, cancellationToken);
            written.Add(path);

            // 1) Backup via port (disk now; Blob later)
            var stamp = DateTime.UtcNow.ToString("yyyyMMddTHHmmssZ");
            var backupFileName =
                $"{Path.GetFileNameWithoutExtension(path)}_{stamp}{Path.GetExtension(path)}";

            await using (var backupStream = File.OpenRead(path))
            {
                await backupStore.SaveAsync(backupStream, backupFileName, cancellationToken);
            }

            // 2) Upload to SharePoint
            var remoteFolder = ResolveRemoteFolder(export.AggregatorName, folders);
            var fileName = Path.GetFileName(path);

            await using (var stream = File.OpenRead(path))
            {
                await sharePointFileUploader.UploadAsync(
                    stream,
                    fileName,
                    remoteFolder,
                    cancellationToken);
            }

            // 3) Delete staging only after successful upload
            File.Delete(path);
        }

        return new ExportRunResult
        {
            SiteId = siteId,
            SourceRowCount = rows.Count,
            WrittenFilePaths = written
        };
    }

    private static string ResolveRemoteFolder(string aggregatorName, ExportFolderOptions folders)
    {
        if (!folders.Folders.TryGetValue(aggregatorName, out var folder) ||
            string.IsNullOrWhiteSpace(folder))
        {
            throw new InvalidOperationException(
                $"No SharePoint folder mapped for aggregator '{aggregatorName}'. " +
                "Add it under SharePoint:Folders in config.");
        }

        return folder;
    }
}