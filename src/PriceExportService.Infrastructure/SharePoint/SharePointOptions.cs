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
}
