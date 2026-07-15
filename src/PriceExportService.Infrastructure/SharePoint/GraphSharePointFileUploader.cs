using Azure.Identity;
using Microsoft.Extensions.Options;
using Microsoft.Graph;
using Microsoft.Graph.Drives.Item.Items.Item.CreateUploadSession;
using Microsoft.Graph.Models;
using PriceExportService.Application.Abstractions;

namespace PriceExportService.Infrastructure.SharePoint;

public sealed class GraphSharePointFileUploader : ISharePointFileUploader
{
    private readonly GraphServiceClient _graph;
    private readonly SharePointOptions _options;

    public GraphSharePointFileUploader(IOptions<SharePointOptions> options)
    {
        _options = options.Value;

        if (string.IsNullOrWhiteSpace(_options.TenantId) ||
            string.IsNullOrWhiteSpace(_options.ClientId) ||
            string.IsNullOrWhiteSpace(_options.ClientSecret))
        {
            throw new InvalidOperationException(
                "SharePoint TenantId, ClientId, and ClientSecret must be configured (user secrets in Development).");
        }

        if (string.IsNullOrWhiteSpace(_options.SiteUrl))
        {
            throw new InvalidOperationException("SharePoint:SiteUrl must be configured.");
        }

        var credential = new ClientSecretCredential(
            _options.TenantId,
            _options.ClientId,
            _options.ClientSecret);

        _graph = new GraphServiceClient(
            credential,
            ["https://graph.microsoft.com/.default"]);
    }

    public async Task UploadAsync(
        Stream content,
        string fileName,
        string folderRelativePath,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        ArgumentException.ThrowIfNullOrWhiteSpace(folderRelativePath);
        ArgumentNullException.ThrowIfNull(content);

        var conflictBehavior = NormalizeConflictBehaviour(_options.ConflictBehaviour);

        var siteIdentifier = ToGraphSiteIdentifier(_options.SiteUrl);
        var site = await _graph.Sites[siteIdentifier]
            .GetAsync(cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException($"SharePoint site not found for '{_options.SiteUrl}'.");

        var drive = await _graph.Sites[site.Id!]
            .Drive
            .GetAsync(cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException("Default document library (drive) not found for the site.");

        var itemPath = $"{folderRelativePath.Trim('/')}/{fileName}";

        // replace: simple PUT is enough and common for POC
        if (conflictBehavior == "replace")
        {
            await _graph.Drives[drive.Id!]
                .Root
                .ItemWithPath(itemPath)
                .Content
                .PutAsync(content, cancellationToken: cancellationToken);
            return;
        }

        // rename / fail: conflictBehavior is set on createUploadSession
        await UploadWithSessionAsync(
            drive.Id!,
            itemPath,
            content,
            conflictBehavior,
            cancellationToken);
    }

    private async Task UploadWithSessionAsync(
        string driveId,
        string itemPath,
        Stream content,
        string conflictBehavior,
        CancellationToken cancellationToken)
    {
        // LargeFileUploadTask needs a seekable stream
        Stream uploadStream = content;
        if (!content.CanSeek)
        {
            var buffer = new MemoryStream();
            await content.CopyToAsync(buffer, cancellationToken);
            buffer.Position = 0;
            uploadStream = buffer;
        }
        else if (content.Position != 0)
        {
            content.Position = 0;
        }

        var sessionBody = new CreateUploadSessionPostRequestBody
        {
            Item = new DriveItemUploadableProperties
            {
                AdditionalData = new Dictionary<string, object>
                {
                    ["@microsoft.graph.conflictBehavior"] = conflictBehavior
                }
            }
        };

        var uploadSession = await _graph.Drives[driveId]
            .Items["root"]
            .ItemWithPath(itemPath)
            .CreateUploadSession
            .PostAsync(sessionBody, cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException("Graph did not return an upload session.");

        var uploadTask = new LargeFileUploadTask<DriveItem>(
            uploadSession,
            uploadStream,
            maxSliceSize: 320 * 1024,
            _graph.RequestAdapter);
        var result = await uploadTask.UploadAsync(cancellationToken: cancellationToken);

        if (result.UploadSucceeded is false)
        {
            throw new InvalidOperationException(
                $"SharePoint upload did not succeed for '{itemPath}' (ConflictBehaviour={conflictBehavior}).");
        }
    }

    private static string NormalizeConflictBehaviour(string? value)
    {
        var normalized = (value ?? "replace").Trim().ToLowerInvariant();
        return normalized switch
        {
            "replace" or "rename" or "fail" => normalized,
            _ => throw new InvalidOperationException(
                $"SharePoint:ConflictBehaviour must be replace, rename, or fail. Got '{value}'.")
        };
    }

    /// <summary>
    /// Graph site path: hostname:  or hostname:/sites/Name
    /// </summary>
    internal static string ToGraphSiteIdentifier(string siteUrl)
    {
        var uri = new Uri(siteUrl);
        var path = uri.AbsolutePath.Trim('/');
        return string.IsNullOrEmpty(path)
            ? $"{uri.Host}:"
            : $"{uri.Host}:/{path}";
    }
}
