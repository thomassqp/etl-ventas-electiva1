namespace EtlVentas.Core.Models;

/// <summary>
/// Configuración centralizada leída desde appsettings.json.
/// Centraliza rutas, cadenas de conexión y URLs en un solo lugar.
/// </summary>
public class ExtractorOptions
{
    public CsvOptions Csv { get; set; } = new();
    public DatabaseOptions Database { get; set; } = new();
    public ApiOptions Api { get; set; } = new();
    public StagingOptions Staging { get; set; } = new();
}

public class CsvOptions
{
    public string FilePath { get; set; } = string.Empty;
    public bool HasHeader { get; set; } = true;
    public string Delimiter { get; set; } = ",";
}

public class DatabaseOptions
{
    public string ConnectionString { get; set; } = string.Empty;
    public string Query { get; set; } = "SELECT * FROM Ventas_Historico";
    public int CommandTimeoutSeconds { get; set; } = 60;
}

public class ApiOptions
{
    public string BaseUrl { get; set; } = string.Empty;
    public string Endpoint { get; set; } = "/api/ventas";
    public string ApiKey { get; set; } = string.Empty;
    public int TimeoutSeconds { get; set; } = 30;
    public int PageSize { get; set; } = 100;
}

public class StagingOptions
{
    public string ConnectionString { get; set; } = string.Empty;
    public string TableName { get; set; } = "STG_VENTAS";
}
