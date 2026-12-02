using Microsoft.EntityFrameworkCore;
using SmartBooks.Domain.Entities;
using SmartBooks.Domain.Interfaces;
using SmartBooks.Infrastructure.Persistence;

namespace SmartBooks.Infrastructure.Repositories;

using SmartBooks.Domain.Queries;

public class IngresoRepository : IIngresoRepository
{
    private readonly SmartBookDbContext _db;
    public IngresoRepository(SmartBookDbContext db) => _db = db;

    public async Task AddAsync(Ingreso ingreso)
    {
        await _db.Ingresos.AddAsync(ingreso);
    }

    public async Task<IReadOnlyList<PrecioLibroLote>> GetUltimosPreciosAsync(IReadOnlyCollection<LibroLote> pares)
    {
        return await _db.Ingresos.AsNoTracking()
            .Where(LibroLoteFilter.Create<Ingreso>(pares))
            .Where(i => !_db.Ingresos.Any(other => other.LibroId == i.LibroId && other.Lote == i.Lote
                && (other.Fecha > i.Fecha || (other.Fecha == i.Fecha && other.Id > i.Id))))
            .Select(i => new PrecioLibroLote(i.LibroId, i.Lote, i.ValorVentaPublico))
            .ToListAsync();
    }

    public async Task<Ingreso?> GetByIdAsync(int id)
    {
        return await _db.Ingresos.FindAsync(id);
    }

    public IQueryable<Ingreso> Queryable() => _db.Ingresos.AsQueryable();

    public async Task SaveChangesAsync()
    {
        await _db.SaveChangesAsync();
    }

    public async Task<int[]> GetLotesAsync(int libroId)
    {

        return await _db.Lotes.AsNoTracking()
            .Where(l => _db.Inventarios.Any(i =>
                i.LibroId == libroId
                && i.StockDisponible > 0
                && i.Lote == l.Codigo))
            .Select(l => l.Codigo)
            .OrderBy(c => c)
            .ToArrayAsync();
    }
}
