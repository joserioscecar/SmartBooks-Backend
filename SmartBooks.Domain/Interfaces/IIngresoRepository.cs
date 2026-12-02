using SmartBooks.Domain.Entities;

namespace SmartBooks.Domain.Interfaces;

using SmartBooks.Domain.Queries;

public interface IIngresoRepository
{
    Task AddAsync(Ingreso ingreso);
    Task<IReadOnlyList<PrecioLibroLote>> GetUltimosPreciosAsync(IReadOnlyCollection<LibroLote> pares);
    Task<Ingreso?> GetByIdAsync(int id);
    IQueryable<Ingreso> Queryable();
    Task SaveChangesAsync();

    Task<int[]> GetLotesAsync(int libroId);
}
