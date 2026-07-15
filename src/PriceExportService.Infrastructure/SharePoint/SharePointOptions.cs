namespace PriceExportService.Infrastructure.SharePoint;

public sealed class SharePointOptions
{
    public const string SectionName = "SharePoint";

    /// <summary>Directory (tenant) ID — from user secrets locally.</summary>
    public string TenantId { get; set; } = string.Empty;

    /// <summary>Application (client) ID — from user secrets locally.</summary>
    public string ClientId { get; set; } = string.Empty;

    /// <summary>Client secret Value — from user secrets locally. Never commit.</summary>
    public string ClientSecret { get; set; } = string.Empty;

    /// <summary>Site URL for Graph (not the AllItems.aspx library UI link).</summary>
    public string SiteUrl { get; set; } = string.Empty;

    public string ConflictBehaviour { get; set; } = "replace";

    /// <summary>How many extra attempts after the first failure (e.g. 3 → up to 4 tries).</summary>
    public int MaxRetryAttempts { get; set; } = 3;

    /// <summary>Base delay in seconds; attempt n waits Base * 2^(n-1) (1s, 2s, 4s…).</summary>
    public int RetryBaseDelaySeconds { get; set; } = 1;
}
