using PriceExportService.Application.Exporting;
using PriceExportService.Application.Formatting;
using PriceExportService.Infrastructure;
using PriceExportService.Worker;
using Serilog;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    var builder = Host.CreateApplicationBuilder(args);

    builder.Services.AddSerilog((services, loggerConfiguration) => loggerConfiguration
        .ReadFrom.Configuration(builder.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext());

    builder.Services.AddInfrastructure(builder.Configuration);
    builder.Services.AddSingleton<IAggregatorFormatter, TalabatAggregatorFormatter>();
    builder.Services.AddSingleton<IAggregatorFormatter, InstashopAggregatorFormatter>();
    builder.Services.AddSingleton<IExportRunner, ExportRunner>();
    builder.Services.AddHostedService<Worker>();

    var host = builder.Build();
    host.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Host terminated unexpectedly");
    throw;
}
finally
{
    Log.CloseAndFlush();
}
