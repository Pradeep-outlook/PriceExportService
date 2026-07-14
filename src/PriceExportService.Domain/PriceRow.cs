namespace PriceExportService.Domain;

public sealed class PriceRow
{
    public string FillStnId { get; init; } = "";
    public string? FillStnName { get; init; }
    public string? PosSrl { get; init; }
    public string? PosDescr { get; init; }
    public decimal? StockUnits { get; init; }
    public string? BarCode { get; init; }
    public decimal? PluPrice { get; init; }
}