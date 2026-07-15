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

        logger.LogInformation(
            "Worker started; site {SiteId}, output {OutputDirectory}",
            siteId,
            outputDir);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var result = await exportRunner.RunAsync(siteId, outputDir, stoppingToken);

                if (result.Succeeded)
                {
                    logger.LogInformation(
                        "Host cycle OK: run {RunId} site {SiteId} — {SuccessCount}/{TotalCount} aggregator(s), {SourceRowCount} source row(s), {ElapsedMs} ms",
                        result.RunId,
                        result.SiteId,
                        result.SuccessCount,
                        result.Outcomes.Count,
                        result.SourceRowCount,
                        result.ElapsedMs);
                }
                else
                {
                    logger.LogWarning(
                        "Host cycle partial failure: run {RunId} site {SiteId} — {SuccessCount} ok, {FailureCount} failed, {ElapsedMs} ms",
                        result.RunId,
                        result.SiteId,
                        result.SuccessCount,
                        result.FailureCount,
                        result.ElapsedMs);

                    foreach (var outcome in result.Outcomes.Where(o => !o.Succeeded))
                    {
                        logger.LogWarning(
                            "  Aggregator {Aggregator} failed: {ErrorMessage}",
                            outcome.AggregatorName,
                            outcome.ErrorMessage);
                    }
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(
                    ex,
                    "Host cycle failed for site {SiteId} (shared setup / unexpected). Will retry next interval.",
                    siteId);
            }

            try
            {
                await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }

        logger.LogInformation("Worker stopping");
    }
}
