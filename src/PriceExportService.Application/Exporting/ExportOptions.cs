namespace PriceExportService.Application.Exporting;

/// <summary>
/// Local export / backup settings. Bound from the Export section.
/// </summary>
public sealed class ExportOptions
{
    public const string SectionName = "Export";

    public string SiteId { get; set; } = "SITE001";
    public string OutputDirectory { get; set; } = "tmp/exports";
    public bool BackupEnabled { get; set; }
    public string BackupDirectory { get; set; } = "tmp/exports/backup";
}