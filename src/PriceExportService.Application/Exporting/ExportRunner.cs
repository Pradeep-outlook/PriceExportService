using System.Diagnostics;
using Microsoft.Extensions.Logging;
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
    IOptions<ExportFolderOptions> folderOptions,
    ILogger<ExportRunner> logger
    ) : IExportRunner
{
    public async Task<ExportRunResult> RunAsync(
        string siteId,
        string outputDirectory,
        CancellationToken cancellationToken = default)
    {
        var runId = Guid.NewGuid().ToString("N")[..8];
        var sw = Stopwatch.StartNew();

        if (!Path.IsPathRooted(outputDirectory))
        {
            outputDirectory = Path.GetFullPath(outputDirectory);
        }

        logger.LogInformation(
            "Export run {RunId} started for site {SiteId}; output {OutputDirectory}",
            runId,
            siteId,
            outputDirectory);

        try
        {
            var rows = await priceRowReader.GetBySiteAsync(siteId, cancellationToken);
            logger.LogInformation(
                "Export run {RunId}: loaded {SourceRowCount} source row(s) for site {SiteId}",
                runId,
                rows.Count,
                siteId);

            var written = new List<string>();
            var outcomes = new List<AggregatorExportOutcome>();
            var folders = folderOptions.Value;

            foreach (var formatter in formatters)
            {
                var aggregator = formatter.AggregatorName;
                var aggSw = Stopwatch.StartNew();
                string? stagingPath = null;

                logger.LogInformation(
                    "Export run {RunId}: starting aggregator {Aggregator}",
                    runId,
                    aggregator);

                try
                {
                    var export = formatter.Format(siteId, rows);
                    stagingPath = await csvFileWriter.WriteAsync(export, outputDirectory, cancellationToken);
                    written.Add(stagingPath);

                    logger.LogInformation(
                        "Export run {RunId}: wrote staging CSV for {Aggregator} to {StagingPath} ({RowCount} row(s))",
                        runId,
                        aggregator,
                        stagingPath,
                        export.Rows.Count);

                    var stamp = DateTime.UtcNow.ToString("yyyyMMddTHHmmssZ");
                    var backupFileName =
                        $"{Path.GetFileNameWithoutExtension(stagingPath)}_{stamp}{Path.GetExtension(stagingPath)}";

                    await using (var backupStream = File.OpenRead(stagingPath))
                    {
                        await backupStore.SaveAsync(backupStream, backupFileName, cancellationToken);
                    }

                    logger.LogInformation(
                        "Export run {RunId}: backed up {Aggregator} as {BackupFileName}",
                        runId,
                        aggregator,
                        backupFileName);

                    var remoteFolder = ResolveRemoteFolder(export.AggregatorName, folders);
                    var fileName = Path.GetFileName(stagingPath);

                    logger.LogInformation(
                        "Export run {RunId}: uploading {Aggregator} file {FileName} to SharePoint folder {RemoteFolder}",
                        runId,
                        aggregator,
                        fileName,
                        remoteFolder);

                    await using (var stream = File.OpenRead(stagingPath))
                    {
                        await sharePointFileUploader.UploadAsync(
                            stream,
                            fileName,
                            remoteFolder,
                            cancellationToken);
                    }

                    File.Delete(stagingPath);

                    logger.LogInformation(
                        "Export run {RunId}: aggregator {Aggregator} succeeded in {ElapsedMs} ms (staging deleted)",
                        runId,
                        aggregator,
                        aggSw.ElapsedMilliseconds);

                    outcomes.Add(new AggregatorExportOutcome
                    {
                        AggregatorName = aggregator,
                        Succeeded = true,
                        StagingPath = stagingPath,
                        ElapsedMs = aggSw.ElapsedMilliseconds
                    });
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    logger.LogError(
                        ex,
                        "Export run {RunId}: aggregator {Aggregator} failed after {ElapsedMs} ms; staging kept at {StagingPath}",
                        runId,
                        aggregator,
                        aggSw.ElapsedMilliseconds,
                        stagingPath ?? "(not created)");

                    outcomes.Add(new AggregatorExportOutcome
                    {
                        AggregatorName = aggregator,
                        Succeeded = false,
                        StagingPath = stagingPath,
                        ErrorMessage = ex.Message,
                        ElapsedMs = aggSw.ElapsedMilliseconds
                    });
                }
            }

            sw.Stop();

            var result = new ExportRunResult
            {
                RunId = runId,
                SiteId = siteId,
                SourceRowCount = rows.Count,
                WrittenFilePaths = written,
                Outcomes = outcomes,
                ElapsedMs = sw.ElapsedMilliseconds
            };

            if (result.Succeeded)
            {
                logger.LogInformation(
                    "Export run {RunId} completed successfully for site {SiteId}: {SuccessCount}/{TotalCount} aggregator(s) in {ElapsedMs} ms",
                    runId,
                    siteId,
                    result.SuccessCount,
                    outcomes.Count,
                    result.ElapsedMs);
            }
            else
            {
                logger.LogWarning(
                    "Export run {RunId} completed with failures for site {SiteId}: {SuccessCount} succeeded, {FailureCount} failed in {ElapsedMs} ms",
                    runId,
                    siteId,
                    result.SuccessCount,
                    result.FailureCount,
                    result.ElapsedMs);
            }

            return result;
        }
        catch (Exception ex)
        {
            sw.Stop();
            logger.LogError(
                ex,
                "Export run {RunId} failed for site {SiteId} after {ElapsedMs} ms (before/during shared setup)",
                runId,
                siteId,
                sw.ElapsedMilliseconds);
            throw;
        }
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
