using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PriceExportService.Application.Abstractions;
using PriceExportService.Infrastructure.Persistence;
using PriceExportService.Application.Formatting;
using PriceExportService.Infrastructure.Csv;
using PriceExportService.Infrastructure.SharePoint;
using PriceExportService.Application.Exporting;
using PriceExportService.Infrastructure.Backup;

namespace PriceExportService.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<OracleOptions>(
            configuration.GetSection(OracleOptions.SectionName));
        
        services.Configure<ExportOptions>(
            configuration.GetSection(ExportOptions.SectionName));

        services.Configure<SharePointOptions>(
            configuration.GetSection(SharePointOptions.SectionName));

        services.Configure<ExportFolderOptions>(
            configuration.GetSection(ExportFolderOptions.SectionName));
            
        services.AddSingleton<IPriceRowReader, OraclePriceRowReader>();
        // Phase 3
        services.AddSingleton<ICsvFileWriter, CsvFileWriter>();
        // Phase 4
        services.AddSingleton<ISharePointFileUploader, GraphSharePointFileUploader>();

        services.AddSingleton<IExportBackupStore, LocalFileExportBackupStore>();
        return services;
    }
}