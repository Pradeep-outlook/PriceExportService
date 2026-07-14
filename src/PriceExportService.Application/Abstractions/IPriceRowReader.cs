using PriceExportService.Domain;

namespace PriceExportService.Application.Abstractions;

public interface IPriceRowReader
{
    Task<IReadOnlyList<PriceRow>> GetBySiteAsync(
        string siteId,
        CancellationToken cancellationToken = default);
}