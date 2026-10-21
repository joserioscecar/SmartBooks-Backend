using SmartBooks.Domain.Entities;

namespace SmartBooks.Domain.Interfaces;

public interface IInventarioRepository
{
    Task AddAsync(Inventario inventario);
    Task<int> SumIngresosByLoteAsync(int libroId, int lote);
    Task<int> SumVentasByLoteAsync(int libroId, int lote);
    Task<Inventario?> GetByCodigoAndLibroAsync(int lote, int libroId);
    Task<IEnumerable<Inventario>> GetLotesByLoteAsync(int? lote, int? libroId = null);
    IQueryable<Inventario> Queryable();
    Task SaveChangesAsync();
}
