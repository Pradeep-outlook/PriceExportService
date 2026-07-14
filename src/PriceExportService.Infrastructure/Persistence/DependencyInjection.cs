using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PriceExportService.Application.Abstractions;
using PriceExportService.Infrastructure.Persistence;
using PriceExportService.Application.Formatting;
using PriceExportService.Infrastructure.Csv;

namespace PriceExportService.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<OracleOptions>(
            configuration.GetSection(OracleOptions.SectionName));

        services.AddSingleton<IPriceRowReader, OraclePriceRowReader>();
        // Phase 3
         services.AddSingleton<ICsvFileWriter, CsvFileWriter>();
        return services;
    }
}