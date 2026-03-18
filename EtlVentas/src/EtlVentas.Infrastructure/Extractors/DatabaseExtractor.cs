using EtlVentas.Core.Interfaces;
using EtlVentas.Core.Models;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Diagnostics;

namespace EtlVentas.Infrastructure.Extractors;

/// <summary>
/// Extrae el historial de ventas desde la base de datos SQL Server externa.
/// Usa ADO.NET directamente para máximo control sobre la consulta y el rendimiento.
/// </summary>
public class DatabaseExtractor : IExtractor<VentaRecord>
{
    private readonly ILogger<DatabaseExtractor> _logger;
    private readonly ExtractorOptions _options;

    public DatabaseExtractor(ILogger<DatabaseExtractor> logger, IOptions<ExtractorOptions> options)
    {
        _logger = logger;
        _options = options.Value;
    }

    public async Task<IEnumerable<VentaRecord>> ExtractAsync(CancellationToken cancellationToken = default)
    {
        var sw = Stopwatch.StartNew();
        _logger.LogInformation("[DB] Iniciando extracción desde base de datos externa");

        var records = new List<VentaRecord>();

        try
        {
            // La cadena de conexión viene de appsettings.json (nunca hardcodeada)
            await using var connection = new SqlConnection(_options.Database.ConnectionString);
            await connection.OpenAsync(cancellationToken);

            await using var command = new SqlCommand(_options.Database.Query, connection)
            {
                CommandTimeout = _options.Database.CommandTimeoutSeconds
            };

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);

            while (await reader.ReadAsync(cancellationToken))
            {
                records.Add(MapToVentaRecord(reader));
            }

            sw.Stop();
            _logger.LogInformation("[DB] Extracción completada. Registros: {Count} | Tiempo: {Ms}ms",
                records.Count, sw.ElapsedMilliseconds);
        }
        catch (SqlException ex)
        {
            _logger.LogError(ex, "[DB] Error SQL durante la extracción. Código: {Number}", ex.Number);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[DB] Error inesperado durante la extracción");
            throw;
        }

        return records;
    }

    private static VentaRecord MapToVentaRecord(SqlDataReader reader) => new()
    {
        NumeroFactura  = reader["NumeroFactura"].ToString()  ?? string.Empty,
        LineaFactura   = Convert.ToInt32(reader["LineaFactura"]),
        CodigoProducto = reader["CodigoProducto"].ToString() ?? string.Empty,
        NombreProducto = reader["NombreProducto"].ToString() ?? string.Empty,
        Categoria      = reader["Categoria"].ToString()      ?? string.Empty,
        CodigoCliente  = reader["CodigoCliente"].ToString()  ?? string.Empty,
        NombreCliente  = reader["NombreCliente"].ToString()  ?? string.Empty,
        Pais           = reader["Pais"].ToString()           ?? string.Empty,
        Region         = reader["Region"].ToString()         ?? string.Empty,
        Ciudad         = reader["Ciudad"].ToString()         ?? string.Empty,
        Cantidad       = Convert.ToDecimal(reader["Cantidad"]),
        PrecioUnitario = Convert.ToDecimal(reader["PrecioUnitario"]),
        DescuentoPct   = reader["DescuentoPct"] == DBNull.Value ? 0 : Convert.ToDecimal(reader["DescuentoPct"]),
        TotalFactura   = Convert.ToDecimal(reader["TotalFactura"]),
        FechaVenta     = Convert.ToDateTime(reader["FechaVenta"]),
        FuenteOrigen   = "SQL_SERVER"
    };
}
