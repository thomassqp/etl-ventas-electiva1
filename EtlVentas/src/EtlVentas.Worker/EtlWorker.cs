using EtlVentas.Core.Interfaces;
using EtlVentas.Core.Models;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Diagnostics;

namespace EtlVentas.Worker;

/// <summary>
/// Worker Service principal. Se ejecuta como servicio de Windows o proceso background.
/// Coordina los tres extractores en paralelo y luego persiste en staging.
/// </summary>
public class EtlWorker : BackgroundService
{
    private readonly ILogger<EtlWorker> _logger;
    private readonly IExtractor<VentaRecord> _csvExtractor;
    private readonly IExtractor<VentaRecord> _dbExtractor;
    private readonly IExtractor<VentaRecord> _apiExtractor;
    private readonly IStagingRepository<VentaRecord> _stagingRepository;

    public EtlWorker(
        ILogger<EtlWorker> logger,
        IEnumerable<IExtractor<VentaRecord>> extractors,
        IStagingRepository<VentaRecord> stagingRepository)
    {
        _logger = logger;
        _stagingRepository = stagingRepository;

        // Resuelve cada extractor por su tipo concreto
        var extractorList = extractors.ToList();
        _csvExtractor = extractorList.OfType<Infrastructure.Extractors.CsvExtractor>().First();
        _dbExtractor  = extractorList.OfType<Infrastructure.Extractors.DatabaseExtractor>().First();
        _apiExtractor = extractorList.OfType<Infrastructure.Extractors.ApiExtractor>().First();
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("=== ETL VENTAS – Iniciando proceso de extracción ===");
        var swTotal = Stopwatch.StartNew();

        try
        {
            // ── PASO 1: Limpiar staging antes de cargar ──────────────────────
            await _stagingRepository.ClearAsync(stoppingToken);

            // ── PASO 2: Extracción en paralelo (rendimiento) ─────────────────
            _logger.LogInformation("Ejecutando extractores en paralelo...");

            var csvTask = _csvExtractor.ExtractAsync(stoppingToken);
            var dbTask  = _dbExtractor.ExtractAsync(stoppingToken);
            var apiTask = _apiExtractor.ExtractAsync(stoppingToken);

            // Espera los tres simultáneamente
            await Task.WhenAll(csvTask, dbTask, apiTask);

            var csvRecords = await csvTask;
            var dbRecords  = await dbTask;
            var apiRecords = await apiTask;

            // ── PASO 3: Consolidar todos los registros ───────────────────────
            var allRecords = csvRecords
                .Concat(dbRecords)
                .Concat(apiRecords)
                .ToList();

            _logger.LogInformation("Total de registros extraídos: {Total} (CSV: {Csv} | DB: {Db} | API: {Api})",
                allRecords.Count,
                csvRecords.Count(),
                dbRecords.Count(),
                apiRecords.Count());

            // ── PASO 4: Guardar en staging ───────────────────────────────────
            await _stagingRepository.SaveAsync(allRecords, stoppingToken);

            swTotal.Stop();
            _logger.LogInformation(
                "=== ETL completado exitosamente. Total: {Count} registros | Tiempo total: {Ms}ms ===",
                allRecords.Count, swTotal.ElapsedMilliseconds);
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning("El proceso ETL fue cancelado.");
        }
        catch (Exception ex)
        {
            _logger.LogCritical(ex, "Error crítico en el proceso ETL. El worker se detendrá.");
            throw;
        }
    }
}
