using SmartBooks.Domain.Entities;

namespace SmartBooks.Domain.Interfaces;

using SmartBooks.Domain.Queries;

public interface IInventarioRepository
{
    Task AddAsync(Inventario inventario);
    Task<IReadOnlyList<InventarioResumen>> GetResumenAsync(int? lote, int? libroId);
    Task<IReadOnlyList<Inventario>> GetParaVentaAsync(IReadOnlyCollection<LibroLote> pares);
    Task<int> SumIngresosByLoteAsync(int libroId, int lote);
    Task<int> SumVentasByLoteAsync(int libroId, int lote);
    Task<Inventario?> GetByCodigoAndLibroAsync(int lote, int libroId);
    Task<IEnumerable<Inventario>> GetLotesByLoteAsync(int? lote, int? libroId = null);
    IQueryable<Inventario> Queryable();
    Task SaveChangesAsync();
}
