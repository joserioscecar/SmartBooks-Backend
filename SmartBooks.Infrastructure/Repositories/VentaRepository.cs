using Microsoft.EntityFrameworkCore;
using SmartBooks.Domain.Interfaces;
using SmartBooks.Infrastructure.Persistence;

namespace SmartBooks.Infrastructure.Repositories;

using SmartBooks.Domain.Queries;

public class VentaRepository : IVentaRepository
{
    private readonly SmartBookDbContext _db;
    public VentaRepository(SmartBookDbContext db) => _db = db;

    public async Task AddAsync(Venta venta)
    {
        await _db.Ventas.AddAsync(venta);
    }

    public async Task<IReadOnlyList<VentaResumen>> SearchResumenAsync(
        DateTime? desde, DateTime? hasta, string? cliente, int? libro, string? nivel)
    {
        var query = _db.Ventas.AsNoTracking();
        if (desde.HasValue)
            query = query.Where(v => v.Fecha >= desde.Value);
        if (hasta.HasValue)
            query = query.Where(v => v.Fecha <= hasta.Value);
        if (!string.IsNullOrWhiteSpace(cliente))
            query = query.Where(v => v.Cliente.Identificacion.Contains(cliente));
        if (libro.HasValue)
            query = query.Where(v => v.Items.Any(i => i.LibroId == libro.Value));
        if (!string.IsNullOrWhiteSpace(nivel))
            query = query.Where(v => v.Items.Any(i => i.Libro.Nivel.Contains(nivel)));

        return await query.Select(v => new VentaResumen
        {
            Id = v.Id,
            NumeroRecibo = v.NumeroRecibo,
            NumeroComprobante = v.NumeroComprobante,
            Total = v.Total,
            Fecha = v.Fecha,
            ClienteNombre = v.Cliente.Nombres
        }).ToListAsync();
    }

    public async Task<Venta?> GetByIdWithDetailsAsync(int id)
    {
        return await _db.Ventas
            .AsNoTracking()
            .Include(v => v.Cliente)
            .Include(v => v.Usuario)
            .Include(v => v.Items).ThenInclude(i => i.Libro)
            .FirstOrDefaultAsync(v => v.Id == id);
    }

    public IQueryable<Venta> QueryableWithDetails()
    {
        return _db.Ventas
            .AsNoTracking()
            .Include(v => v.Cliente)
            .Include(v => v.Items)
            .ThenInclude(i => i.Libro);
    }

    public IQueryable<Venta> Queryable() => _db.Ventas;

    public async Task<int> CountAsync()
    {
        return await _db.Ventas.CountAsync();
    }

    public async Task SaveChangesAsync()
    {
        await _db.SaveChangesAsync();
    }

    public Task<int> CountMonthAsync(DateOnly date)
    {
        return _db.Ventas
            .Where(v => v.Fecha.Year == date.Year && v.Fecha.Month == date.Month)
            .CountAsync();
    }


    public Task<decimal> TotalMonthAsync(DateOnly date)
    {
        return _db.Ventas
            .Where(v => v.Fecha.Year == date.Year && v.Fecha.Month == date.Month)
            .SumAsync(v => v.Total);
    }

    public async Task<IEnumerable<Venta>> GetByDateAsync(DateOnly date)
    {
        return await QueryableWithDetails()
            .Where(v => v.Fecha.Year == date.Year
                && v.Fecha.Month == date.Month
                && v.Fecha.Day == date.Day)
            .ToListAsync();
    }
}
