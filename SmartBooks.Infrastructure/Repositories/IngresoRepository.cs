using Microsoft.EntityFrameworkCore;
using SmartBooks.Domain.Entities;
using SmartBooks.Domain.Interfaces;
using SmartBooks.Infrastructure.Persistence;

namespace SmartBooks.Infrastructure.Repositories;

public class IngresoRepository : IIngresoRepository
{
    private readonly SmartBookDbContext _db;
    public IngresoRepository(SmartBookDbContext db) => _db = db;

    public async Task AddAsync(Ingreso ingreso)
    {
        await _db.Ingresos.AddAsync(ingreso);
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
