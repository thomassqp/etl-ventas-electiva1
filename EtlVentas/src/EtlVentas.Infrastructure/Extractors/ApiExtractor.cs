using EtlVentas.Core.Interfaces;
using EtlVentas.Core.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Diagnostics;
using System.Net.Http.Headers;
using System.Text.Json;

namespace EtlVentas.Infrastructure.Extractors;

/// <summary>
/// Extrae datos de ventas desde una API REST externa usando paginación.
/// Usa IHttpClientFactory para reutilización eficiente de conexiones HTTP.
/// </summary>
public class ApiExtractor : IExtractor<VentaRecord>
{
    private readonly ILogger<ApiExtractor> _logger;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ExtractorOptions _options;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public ApiExtractor(
        ILogger<ApiExtractor> logger,
        IHttpClientFactory httpClientFactory,
        IOptions<ExtractorOptions> options)
    {
        _logger = logger;
        _httpClientFactory = httpClientFactory;
        _options = options.Value;
    }

    public async Task<IEnumerable<VentaRecord>> ExtractAsync(CancellationToken cancellationToken = default)
    {
        var sw = Stopwatch.StartNew();
        _logger.LogInformation("[API] Iniciando extracción desde: {BaseUrl}{Endpoint}",
            _options.Api.BaseUrl, _options.Api.Endpoint);

        var allRecords = new List<VentaRecord>();
        var page = 1;
        bool hasMore;

        try
        {
            var client = _httpClientFactory.CreateClient("EtlApiClient");

            // La API Key viene de appsettings.json, nunca hardcodeada en el código
            client.DefaultRequestHeaders.Add("X-Api-Key", _options.Api.ApiKey);
            client.DefaultRequestHeaders.Accept.Add(
                new MediaTypeWithQualityHeaderValue("application/json"));

            // Paginación automática: consume todas las páginas disponibles
            do
            {
                var url = $"{_options.Api.Endpoint}?page={page}&pageSize={_options.Api.PageSize}";
                _logger.LogDebug("[API] Consultando página {Page}: {Url}", page, url);

                var response = await client.GetAsync(url, cancellationToken);
                response.EnsureSuccessStatusCode();

                var json = await response.Content.ReadAsStringAsync(cancellationToken);
                var apiResponse = JsonSerializer.Deserialize<ApiPagedResponse>(json, JsonOptions);

                if (apiResponse?.Data == null || !apiResponse.Data.Any())
                    break;

                var mapped = apiResponse.Data.Select(MapToVentaRecord);
                allRecords.AddRange(mapped);

                hasMore = apiResponse.HasNextPage;
                page++;

                _logger.LogDebug("[API] Página {Page} procesada. Registros acumulados: {Total}",
                    page - 1, allRecords.Count);

            } while (hasMore && !cancellationToken.IsCancellationRequested);

            sw.Stop();
            _logger.LogInformation("[API] Extracción completada. Registros: {Count} | Páginas: {Pages} | Tiempo: {Ms}ms",
                allRecords.Count, page - 1, sw.ElapsedMilliseconds);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "[API] Error HTTP durante la extracción. StatusCode: {Status}", ex.StatusCode);
            throw;
        }
        catch (TaskCanceledException ex)
        {
            _logger.LogError(ex, "[API] Timeout o cancelación durante la extracción");
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[API] Error inesperado durante la extracción");
            throw;
        }

        return allRecords;
    }

    private static VentaRecord MapToVentaRecord(ApiVentaDto dto) => new()
    {
        NumeroFactura  = dto.NumeroFactura,
        LineaFactura   = dto.LineaFactura,
        CodigoProducto = dto.CodigoProducto,
        NombreProducto = dto.NombreProducto,
        Categoria      = dto.Categoria,
        CodigoCliente  = dto.CodigoCliente,
        NombreCliente  = dto.NombreCliente,
        Pais           = dto.Pais,
        Region         = dto.Region,
        Ciudad         = dto.Ciudad,
        Cantidad       = dto.Cantidad,
        PrecioUnitario = dto.PrecioUnitario,
        DescuentoPct   = dto.DescuentoPct,
        TotalFactura   = dto.TotalFactura,
        FechaVenta     = dto.FechaVenta,
        FuenteOrigen   = "API"
    };
}

// DTOs para deserializar la respuesta de la API
public class ApiPagedResponse
{
    public List<ApiVentaDto> Data { get; set; } = new();
    public bool HasNextPage { get; set; }
    public int TotalRecords { get; set; }
}

public class ApiVentaDto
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
    public decimal TotalFactura  { get; set; }
    public DateTime FechaVenta   { get; set; }
}
