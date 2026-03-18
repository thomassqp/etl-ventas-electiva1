namespace EtlVentas.Core.Interfaces;

/// <summary>
/// Contrato para guardar datos en el área de staging
/// antes de cargarlos al Data Warehouse.
/// </summary>
public interface IStagingRepository<T>
{
    Task SaveAsync(IEnumerable<T> records, CancellationToken cancellationToken = default);
    Task<int> CountAsync(CancellationToken cancellationToken = default);
    Task ClearAsync(CancellationToken cancellationToken = default);
}
