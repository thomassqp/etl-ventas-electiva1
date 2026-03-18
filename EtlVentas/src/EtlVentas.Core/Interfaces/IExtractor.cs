namespace EtlVentas.Core.Interfaces;

/// <summary>
/// Contrato base para todos los extractores de datos.
/// Cada fuente (CSV, BD, API) implementa esta interfaz.
/// </summary>
public interface IExtractor<T>
{
    /// <summary>
    /// Extrae registros de la fuente de datos configurada.
    /// </summary>
    Task<IEnumerable<T>> ExtractAsync(CancellationToken cancellationToken = default);
}
