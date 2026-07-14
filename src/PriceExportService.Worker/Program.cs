using PriceExportService.Infrastructure;
using PriceExportService.Worker;
using PriceExportService.Application.Formatting;
using PriceExportService.Application.Exporting;


var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddSingleton<IAggregatorFormatter, TalabatAggregatorFormatter>();
builder.Services.AddSingleton<IAggregatorFormatter, InstashopAggregatorFormatter>();
builder.Services.AddSingleton<IExportRunner, ExportRunner>();
builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();