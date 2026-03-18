using CsvHelper;
using CsvHelper.Configuration;
using EtlVentas.Core.Interfaces;
using EtlVentas.Core.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Diagnostics;
using System.Globalization;

namespace EtlVentas.Infrastructure.Extractors;

/// <summary>
/// Extrae registros de ventas desde un archivo CSV.
/// Usa CsvHelper para lectura eficiente y validación de formato.
/// </summary>
public class CsvExtractor : IExtractor<VentaRecord>
{
    private readonly ILogger<CsvExtractor> _logger;
    private readonly ExtractorOptions _options;

    public CsvExtractor(ILogger<CsvExtractor> logger, IOptions<ExtractorOptions> options)
    {
        _logger = logger;
        _options = options.Value;
    }

    public async Task<IEnumerable<VentaRecord>> ExtractAsync(CancellationToken cancellationToken = default)
    {
        var sw = Stopwatch.StartNew();
        _logger.LogInformation("[CSV] Iniciando extracción desde: {FilePath}", _options.Csv.FilePath);

        var records = new List<VentaRecord>();

        try
        {
            if (!File.Exists(_options.Csv.FilePath))
            {
                _logger.LogWarning("[CSV] Archivo no encontrado: {FilePath}", _options.Csv.FilePath);
                return records;
            }

            var config = new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                HasHeaderRecord = _options.Csv.HasHeader,
                Delimiter = _options.Csv.Delimiter,
                MissingFieldFound = null,         // tolera columnas faltantes
                BadDataFound = context =>
                    _logger.LogWarning("[CSV] Dato inválido en fila {Row}: {Field}",
                        context.Context.Parser.Row, context.Field)
            };

            // Lectura asíncrona del archivo completo
            await using var stream = new FileStream(_options.Csv.FilePath,
                FileMode.Open, FileAccess.Read, FileShare.Read,
                bufferSize: 4096, useAsync: true);

            using var reader = new StreamReader(stream);
            using var csv = new CsvReader(reader, config);

            await foreach (var row in csv.GetRecordsAsync<CsvVentaRow>(cancellationToken))
            {
                records.Add(MapToVentaRecord(row));
            }

            sw.Stop();
            _logger.LogInformation("[CSV] Extracción completada. Registros: {Count} | Tiempo: {Ms}ms",
                records.Count, sw.ElapsedMilliseconds);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[CSV] Error durante la extracción");
            throw;
        }

        return records;
    }

    private static VentaRecord MapToVentaRecord(CsvVentaRow row) => new()
    {
        NumeroFactura  = row.NumeroFactura,
        LineaFactura   = row.LineaFactura,
        CodigoProducto = row.CodigoProducto,
        NombreProducto = row.NombreProducto,
        Categoria      = row.Categoria,
        CodigoCliente  = row.CodigoCliente,
        NombreCliente  = row.NombreCliente,
        Pais           = row.Pais,
        Region         = row.Region,
        Ciudad         = row.Ciudad,
        Cantidad       = row.Cantidad,
        PrecioUnitario = row.PrecioUnitario,
        DescuentoPct   = row.DescuentoPct,
        TotalFactura   = row.Cantidad * row.PrecioUnitario * (1 - row.DescuentoPct / 100),
        FechaVenta     = row.FechaVenta,
        FuenteOrigen   = "CSV"
    };
}

/// <summary>
/// Clase interna que mapea directamente las columnas del CSV.
/// El nombre de cada propiedad debe coincidir con el encabezado del archivo.
/// </summary>
public class CsvVentaRow
{
    public string NumeroFactura  { get; set; } = string.Empty;
    public int    LineaFactura   { get; set; }
    public string CodigoProducto { get; set; } = string.Empty;
    public string NombreProducto { get; set; } = string.Empty;
    public string Categoria      { get; set; } = string.Empty;
    public string CodigoCliente  { get; set; } = string.Empty;
    public string NombreCliente  { get; set; } = string.Empty;
    public string Pais           { get; set; } = string.Empty;
    public string Region         { get; set; } = string.Empty;
    public string Ciudad         { get; set; } = string.Empty;
    public decimal Cantidad      { get; set; }
    public decimal PrecioUnitario{ get; set; }
    public decimal DescuentoPct  { get; set; }
    public DateTime FechaVenta   { get; set; }
}
