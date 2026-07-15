using Azure.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Graph;
using Microsoft.Graph.Drives.Item.Items.Item.CreateUploadSession;
using Microsoft.Graph.Models;
using PriceExportService.Application.Abstractions;
using Microsoft.Graph.Models.ODataErrors;

namespace PriceExportService.Infrastructure.SharePoint;

public sealed class GraphSharePointFileUploader : ISharePointFileUploader
{
    private readonly GraphServiceClient _graph;
    private readonly SharePointOptions _options;
    private readonly ILogger<GraphSharePointFileUploader> _logger;
    public GraphSharePointFileUploader(
        IOptions<SharePointOptions> options,
        ILogger<GraphSharePointFileUploader> logger)
    {
        _options = options.Value;
        _logger = logger;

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
        var itemPath = $"{folderRelativePath.Trim('/')}/{fileName}";
        var maxAttempts = Math.Max(0, _options.MaxRetryAttempts) + 1;
        var baseDelay = TimeSpan.FromSeconds(Math.Max(1, _options.RetryBaseDelaySeconds));

        _logger.LogInformation(
            "Graph upload starting: {ItemPath} (ConflictBehaviour={ConflictBehaviour}, MaxAttempts={MaxAttempts})",
            itemPath,
            conflictBehavior,
            maxAttempts);

        Exception? lastError = null;

        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            try
            {
                if (content.CanSeek)
                {
                    content.Position = 0;
                }

                await UploadOnceAsync(content, itemPath, conflictBehavior, cancellationToken);
                return;
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
            {
                lastError = ex;

                if (!IsTransient(ex) || attempt >= maxAttempts)
                {
                    _logger.LogError(
                        ex,
                        "Graph upload failed for {ItemPath} on attempt {Attempt}/{MaxAttempts} (no more retries)",
                        itemPath,
                        attempt,
                        maxAttempts);
                    throw;
                }

                var delay = baseDelay * Math.Pow(2, attempt - 1);
                _logger.LogWarning(
                    ex,
                    "Graph upload transient failure for {ItemPath} on attempt {Attempt}/{MaxAttempts}; retrying in {DelaySeconds:0}s",
                    itemPath,
                    attempt,
                    maxAttempts,
                    delay.TotalSeconds);

                await Task.Delay(delay, cancellationToken);
            }
        }

        throw lastError ?? new InvalidOperationException($"Graph upload failed for '{itemPath}'.");
    }
    private async Task UploadOnceAsync(
    Stream content,
    string itemPath,
    string conflictBehavior,
    CancellationToken cancellationToken)
    {
        
        
        var siteIdentifier = ToGraphSiteIdentifier(_options.SiteUrl);
        var site = await _graph.Sites[siteIdentifier]
            .GetAsync(cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException($"SharePoint site not found for '{_options.SiteUrl}'.");

        var drive = await _graph.Sites[site.Id!]
            .Drive
            .GetAsync(cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException("Default document library (drive) not found for the site.");

        _logger.LogDebug(
            "Resolved SharePoint site {SiteId} drive {DriveId} for {SiteUrl}",
            site.Id,
            drive.Id,
            _options.SiteUrl);

        if (conflictBehavior == "replace")
        {
            await _graph.Drives[drive.Id!]
                .Root
                .ItemWithPath(itemPath)
                .Content
                .PutAsync(content, cancellationToken: cancellationToken);

            _logger.LogInformation("Graph upload succeeded (replace PUT): {ItemPath}", itemPath);
            return;
        }

        await UploadWithSessionAsync(
            drive.Id!,
            itemPath,
            content,
            conflictBehavior,
            cancellationToken);

        _logger.LogInformation(
            "Graph upload succeeded (session, ConflictBehaviour={ConflictBehaviour}): {ItemPath}",
            conflictBehavior,
            itemPath);
    }

    private async Task UploadWithSessionAsync(
        string driveId,
        string itemPath,
        Stream content,
        string conflictBehavior,
        CancellationToken cancellationToken)
    {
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

    private static bool IsTransient(Exception ex)
    {
        if (ex is HttpRequestException or IOException or TimeoutException)
        {
            return true;
        }

        // TaskCanceledException often means HTTP timeout (not user cancel — that was filtered above)
        if (ex is TaskCanceledException)
        {
            return true;
        }

        if (ex is ODataError odata)
        {
            var code = odata.ResponseStatusCode;
            return code is 408 or 429 or 500 or 502 or 503 or 504;
        }

        // Nested Graph / SDK wrappers
        return ex.InnerException is not null && IsTransient(ex.InnerException);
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
