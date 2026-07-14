using PriceExportService.Application.Exporting;

namespace PriceExportService.Worker;

public sealed class Worker(
    ILogger<Worker> logger,
    IExportRunner exportRunner,
    IConfiguration configuration) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var siteId = configuration["Export:SiteId"] ?? "SITE001";
        var outputDir = configuration["Export:OutputDirectory"] ?? "tmp/exports";

        while (!stoppingToken.IsCancellationRequested)
        {
            var result = await exportRunner.RunAsync(siteId, outputDir, stoppingToken);

            logger.LogInformation(
                "Site {SiteId}: {Count} source row(s), {FileCount} file(s) written",
                result.SiteId,
                result.SourceRowCount,
                result.WrittenFilePaths.Count);

            foreach (var path in result.WrittenFilePaths)
            {
                logger.LogInformation("Wrote: {Path}", path);
            }

            await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
        }
    }
}