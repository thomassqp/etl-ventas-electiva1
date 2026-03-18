namespace EtlVentas.Core.Models;

/// <summary>
/// Representa un registro de venta extraído de cualquier fuente.
/// Este modelo unificado permite que los tres extractores
/// produzcan el mismo tipo de dato hacia el staging.
/// </summary>
public class VentaRecord
{
    public string NumeroFactura { get; set; } = string.Empty;
    public int LineaFactura { get; set; }
    public string CodigoProducto { get; set; } = string.Empty;
    public string NombreProducto { get; set; } = string.Empty;
    public string Categoria { get; set; } = string.Empty;
    public string CodigoCliente { get; set; } = string.Empty;
    public string NombreCliente { get; set; } = string.Empty;
    public string Pais { get; set; } = string.Empty;
    public string Region { get; set; } = string.Empty;
    public string Ciudad { get; set; } = string.Empty;
    public decimal Cantidad { get; set; }
    public decimal PrecioUnitario { get; set; }
    public decimal DescuentoPct { get; set; }
    public decimal TotalFactura { get; set; }
    public DateTime FechaVenta { get; set; }
    public string FuenteOrigen { get; set; } = string.Empty; // CSV | API | SQL_SERVER
    public DateTime FechaCarga { get; set; } = DateTime.UtcNow;
}
