using Microsoft.EntityFrameworkCore;
using SmartBooks.Domain.Entities;
using SmartBooks.Domain.Interfaces;
using SmartBooks.Infrastructure.Persistence;

namespace SmartBooks.Infrastructure.Repositories;

using SmartBooks.Domain.Queries;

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

    public async Task<IReadOnlyList<InventarioResumen>> GetResumenAsync(int? lote, int? libroId)
    {
        var query = _db.Inventarios.AsNoTracking().Where(i => !i.Libro.Eliminado);
        if (lote.HasValue)
            query = query.Where(i => i.Lote == lote.Value);
        if (libroId.HasValue)
            query = query.Where(i => i.LibroId == libroId.Value);

        return await query.OrderBy(i => i.Lote).Select(i => new InventarioResumen
        {
            LibroId = i.LibroId,
            NombreLibro = i.Libro.Nombre,
            NivelLibro = i.Libro.Nivel,
            TipoLibro = i.Libro.Tipo,
            Lote = i.Lote,
            StockDisponible = i.StockDisponible,
            CantidadIngresada = _db.Ingresos
                .Where(x => x.LibroId == i.LibroId && x.Lote == i.Lote)
                .Sum(x => (int?)x.Unidades) ?? 0,
            CantidadVendida = _db.VentaItems
                .Where(x => x.LibroId == i.LibroId && x.Lote == i.Lote)
                .Sum(x => (int?)x.Cantidad) ?? 0
        }).ToListAsync();
    }

    public async Task<IReadOnlyList<Inventario>> GetParaVentaAsync(IReadOnlyCollection<LibroLote> pares)
    {
        // Tracking is required: stock changes are saved with the sale in the shared DbContext.
        return await _db.Inventarios.Where(LibroLoteFilter.Create<Inventario>(pares))
            .Where(i => !i.Libro.Eliminado)
            .OrderBy(i => i.Id).ToListAsync();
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
            .Where(i => !i.Libro.Eliminado)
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
