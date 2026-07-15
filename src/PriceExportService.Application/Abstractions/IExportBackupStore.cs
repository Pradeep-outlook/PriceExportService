namespace PriceExportService.Application.Abstractions;

/// <summary>
/// Port for audit/backup copies of export files (disk now, Blob in Phase 7).
/// </summary>
public interface IExportBackupStore
{
    /// <summary>
    /// Saves a backup with the given file name (caller supplies timestamped name).
    /// No-op when backup is disabled in config (implementation may also no-op).
    /// </summary>
    Task SaveAsync(
        Stream content,
        string backupFileName,
        CancellationToken cancellationToken = default);
}