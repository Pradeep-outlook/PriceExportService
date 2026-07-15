namespace PriceExportService.Application.Abstractions;

/// <summary>
/// Port for uploading a file to SharePoint (implemented in Infrastructure via Microsoft Graph).
/// </summary>
public interface ISharePointFileUploader
{
    /// <summary>
    /// Uploads <paramref name="content"/> as <paramref name="fileName"/> under
    /// <paramref name="folderRelativePath"/> in the configured document library.
    /// Example folder: <c>Exports/Talabat</c> or <c>Exports/Instashop</c>.
    /// </summary>
    Task UploadAsync(
        Stream content,
        string fileName,
        string folderRelativePath,
        CancellationToken cancellationToken = default);
}
