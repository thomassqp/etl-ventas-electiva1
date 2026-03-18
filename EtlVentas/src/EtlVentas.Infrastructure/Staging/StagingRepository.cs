using EtlVentas.Core.Interfaces;
using EtlVentas.Core.Models;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Diagnostics;

namespace EtlVentas.Infrastructure.Staging;

/// <summary>
/// Persiste los registros extraídos en la tabla de staging STG_VENTAS
/// dentro del Data Warehouse, usando inserción en lotes (bulk insert).
/// </summary>
public class StagingRepository : IStagingRepository<VentaRecord>
{
    private readonly ILogger<StagingRepository> _logger;
    private readonly ExtractorOptions _options;

    public StagingRepository(ILogger<StagingRepository> logger, IOptions<ExtractorOptions> options)
    {
        _logger = logger;
        _options = options.Value;
    }

    public async Task SaveAsync(IEnumerable<VentaRecord> records, CancellationToken cancellationToken = default)
    {
        var list = records.ToList();
        if (!list.Any())
        {
            _logger.LogWarning("[STAGING] No hay registros para guardar.");
            return;
        }

        var sw = Stopwatch.StartNew();
        _logger.LogInformation("[STAGING] Guardando {Count} registros en {Table}",
            list.Count, _options.Staging.TableName);

        await using var connection = new SqlConnection(_options.Staging.ConnectionString);
        await connection.OpenAsync(cancellationToken);

        // Inserción en lotes de 500 para evitar timeouts con grandes volúmenes
        const int batchSize = 500;
        var batches = list.Chunk(batchSize);
        var totalInserted = 0;

        foreach (var batch in batches)
        {
            await InsertBatchAsync(connection, batch, cancellationToken);
            totalInserted += batch.Length;
            _logger.LogDebug("[STAGING] Lote insertado: {Inserted}/{Total}", totalInserted, list.Count);
        }

        sw.Stop();
        _logger.LogInformation("[STAGING] Guardado completado. Total: {Count} registros | Tiempo: {Ms}ms",
            totalInserted, sw.ElapsedMilliseconds);
    }

    private static async Task InsertBatchAsync(
        SqlConnection connection,
        IEnumerable<VentaRecord> batch,
        CancellationToken cancellationToken)
    {
        const string sql = @"
            INSERT INTO STG_VENTAS (
                NumeroFactura, LineaFactura, CodigoProducto, NombreProducto,
                Categoria, CodigoCliente, NombreCliente, Pais, Region, Ciudad,
                Cantidad, PrecioUnitario, DescuentoPct, TotalFactura,
                FechaVenta, FuenteOrigen, FechaCarga
            ) VALUES (
                @NumeroFactura, @LineaFactura, @CodigoProducto, @NombreProducto,
                @Categoria, @CodigoCliente, @NombreCliente, @Pais, @Region, @Ciudad,
                @Cantidad, @PrecioUnitario, @DescuentoPct, @TotalFactura,
                @FechaVenta, @FuenteOrigen, @FechaCarga
            )";

        foreach (var record in batch)
        {
            await using var cmd = new SqlCommand(sql, connection);
            cmd.Parameters.AddWithValue("@NumeroFactura",  record.NumeroFactura);
            cmd.Parameters.AddWithValue("@LineaFactura",   record.LineaFactura);
            cmd.Parameters.AddWithValue("@CodigoProducto", record.CodigoProducto);
            cmd.Parameters.AddWithValue("@NombreProducto", record.NombreProducto);
            cmd.Parameters.AddWithValue("@Categoria",      record.Categoria);
            cmd.Parameters.AddWithValue("@CodigoCliente",  record.CodigoCliente);
            cmd.Parameters.AddWithValue("@NombreCliente",  record.NombreCliente);
            cmd.Parameters.AddWithValue("@Pais",           record.Pais);
            cmd.Parameters.AddWithValue("@Region",         record.Region);
            cmd.Parameters.AddWithValue("@Ciudad",         record.Ciudad);
            cmd.Parameters.AddWithValue("@Cantidad",       record.Cantidad);
            cmd.Parameters.AddWithValue("@PrecioUnitario", record.PrecioUnitario);
            cmd.Parameters.AddWithValue("@DescuentoPct",   record.DescuentoPct);
            cmd.Parameters.AddWithValue("@TotalFactura",   record.TotalFactura);
            cmd.Parameters.AddWithValue("@FechaVenta",     record.FechaVenta);
            cmd.Parameters.AddWithValue("@FuenteOrigen",   record.FuenteOrigen);
            cmd.Parameters.AddWithValue("@FechaCarga",     record.FechaCarga);
            await cmd.ExecuteNonQueryAsync(cancellationToken);
        }
    }

    public async Task<int> CountAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = new SqlConnection(_options.Staging.ConnectionString);
        await connection.OpenAsync(cancellationToken);
        await using var cmd = new SqlCommand($"SELECT COUNT(*) FROM {_options.Staging.TableName}", connection);
        return (int)(await cmd.ExecuteScalarAsync(cancellationToken) ?? 0);
    }

    public async Task ClearAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("[STAGING] Limpiando tabla {Table}", _options.Staging.TableName);
        await using var connection = new SqlConnection(_options.Staging.ConnectionString);
        await connection.OpenAsync(cancellationToken);
        await using var cmd = new SqlCommand($"TRUNCATE TABLE {_options.Staging.TableName}", connection);
        await cmd.ExecuteNonQueryAsync(cancellationToken);
    }
}
