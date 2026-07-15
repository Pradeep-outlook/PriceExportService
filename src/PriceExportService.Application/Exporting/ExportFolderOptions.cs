namespace PriceExportService.Application.Exporting;

/// <summary>
/// Maps AggregatorName → SharePoint folder path.
/// Bound from the SharePoint section (SharePoint:Folders).
/// </summary>
public sealed class ExportFolderOptions
{
    public const string SectionName = "SharePoint";

    public Dictionary<string, string> Folders { get; set; } =
        new(StringComparer.OrdinalIgnoreCase);
}