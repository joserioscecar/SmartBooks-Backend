using Microsoft.EntityFrameworkCore;
using SmartBooks.Domain.Entities;
using SmartBooks.Domain.Interfaces;
using SmartBooks.Infrastructure.Persistence;

namespace SmartBooks.Infrastructure.Repositories;

public class InventarioRepository : IInventarioRepository
{
    private readonly SmartBookDbContext _db;

    public InventarioRepository(SmartBookDbContext db)
    {
        _db = db;
    }

    public async Task AddAsync(Inventario inventario)
    {
        await _db.Inventarios.AddAsync(inventario);
    }

    public async Task<int> SumIngresosByLoteAsync(int libroId, int lote)
    {
        return await _db.Ingresos
            .Where(i => i.Lote == lote && i.LibroId == libroId)
            .SumAsync(i => i.Unidades);
    }

    public async Task<int> SumVentasByLoteAsync(int libroId, int lote)
    {
        return await _db.VentaItems
            .Where(v => v.Lote == lote && v.LibroId == libroId)
            .SumAsync(v => v.Cantidad);
    }

    public async Task<Inventario?> GetByCodigoAndLibroAsync(int lote, int libroId)
    {
        return await _db.Inventarios
            .Where(l => l.Lote == lote && l.LibroId == libroId)
            .OrderBy(l => l.Id)
            .FirstOrDefaultAsync();
    }

    public async Task<IEnumerable<Inventario>> GetLotesByLoteAsync(int? lote, int? libroId = null)
    {
        IQueryable<Inventario> query = _db.Inventarios
            .AsNoTracking()
            .Include(l => l.Libro);

        if (lote.HasValue)
            query = query.Where(l => l.Lote == lote.Value);

        if (libroId.HasValue)
            query = query.Where(l => l.LibroId == libroId.Value);

        return await query
            .OrderBy(l => l.Lote)
            .ToListAsync();
    }

    public IQueryable<Inventario> Queryable()
    {
        return _db.Inventarios.AsNoTracking();
    }

    public async Task SaveChangesAsync()
    {
        await _db.SaveChangesAsync();
    }
}
