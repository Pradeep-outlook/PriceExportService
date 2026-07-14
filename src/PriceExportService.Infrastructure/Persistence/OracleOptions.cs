namespace PriceExportService.Infrastructure.Persistence;

public sealed class OracleOptions
{
    public const string SectionName = "Oracle";

    public string ConnectionString { get; set; } = string.Empty;
}