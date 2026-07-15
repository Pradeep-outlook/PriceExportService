using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PriceExportService.Application.Abstractions;
using PriceExportService.Application.Exporting;

namespace PriceExportService.Infrastructure.Backup;

public sealed class LocalFileExportBackupStore(
    IOptions<ExportOptions> options,
    ILogger<LocalFileExportBackupStore> logger) : IExportBackupStore
{
    public async Task SaveAsync(
        Stream content,
        string backupFileName,
        CancellationToken cancellationToken = default)
    {
        var settings = options.Value;
        if (!settings.BackupEnabled)
        {
            logger.LogDebug(
                "Backup skipped (Export:BackupEnabled=false) for {BackupFileName}",
                backupFileName);
            return;
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(backupFileName);
        ArgumentNullException.ThrowIfNull(content);

        var backupDirectory = settings.BackupDirectory;
        if (!Path.IsPathRooted(backupDirectory))
        {
            backupDirectory = Path.GetFullPath(backupDirectory);
        }

        Directory.CreateDirectory(backupDirectory);

        var backupPath = Path.Combine(backupDirectory, backupFileName);
        await using var file = File.Create(backupPath);
        await content.CopyToAsync(file, cancellationToken);

        logger.LogInformation("Backup saved to {BackupPath}", backupPath);
    }
}
