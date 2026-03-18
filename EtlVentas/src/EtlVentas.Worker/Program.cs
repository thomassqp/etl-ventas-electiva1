using EtlVentas.Core.Interfaces;
using EtlVentas.Core.Models;
using EtlVentas.Infrastructure.Extractors;
using EtlVentas.Infrastructure.Staging;
using EtlVentas.Worker;
using Serilog;

// ── Configuración de Serilog ─────────────────────────────────────────────────
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console(outputTemplate:
        "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}")
    .WriteTo.File("logs/etl-.log",
        rollingInterval: RollingInterval.Day,
        retainedFileCountLimit: 30,
        outputTemplate:
        "[{Timestamp:yyyy-MM-dd HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}")
    .MinimumLevel.Information()
    .CreateLogger();

var builder = Host.CreateApplicationBuilder(args);

// ── Serilog como proveedor de logging ────────────────────────────────────────
builder.Logging.ClearProviders();
builder.Services.AddSerilog();

// ── Configuración tipada desde appsettings.json ──────────────────────────────
builder.Services.Configure<ExtractorOptions>(
    builder.Configuration.GetSection("Extractor"));

// ── Registro de HttpClient con timeout configurado ───────────────────────────
builder.Services.AddHttpClient("EtlApiClient", client =>
{
    var apiOptions = builder.Configuration
        .GetSection("Extractor:Api")
        .Get<ApiOptions>() ?? new ApiOptions();

    client.BaseAddress = new Uri(apiOptions.BaseUrl);
    client.Timeout = TimeSpan.FromSeconds(apiOptions.TimeoutSeconds);
});

// ── Registro de extractores (uno por fuente) ─────────────────────────────────
builder.Services.AddSingleton<CsvExtractor>();
builder.Services.AddSingleton<DatabaseExtractor>();
builder.Services.AddSingleton<ApiExtractor>();

// Registra todos como IExtractor<VentaRecord> para inyección colectiva
builder.Services.AddSingleton<IExtractor<VentaRecord>>(sp => sp.GetRequiredService<CsvExtractor>());
builder.Services.AddSingleton<IExtractor<VentaRecord>>(sp => sp.GetRequiredService<DatabaseExtractor>());
builder.Services.AddSingleton<IExtractor<VentaRecord>>(sp => sp.GetRequiredService<ApiExtractor>());

// ── Repositorio de staging ───────────────────────────────────────────────────
builder.Services.AddSingleton<IStagingRepository<VentaRecord>, StagingRepository>();

// ── Worker Service principal ─────────────────────────────────────────────────
builder.Services.AddHostedService<EtlWorker>();

var host = builder.Build();

try
{
    Log.Information("Iniciando ETL Ventas Worker Service...");
    await host.RunAsync();
}
catch (Exception ex)
{
    Log.Fatal(ex, "El host terminó de forma inesperada");
}
finally
{
    await Log.CloseAndFlushAsync();
}
