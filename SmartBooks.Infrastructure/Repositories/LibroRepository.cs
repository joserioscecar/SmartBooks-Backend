using Microsoft.EntityFrameworkCore;
using SmartBooks.Domain.Entities;
using SmartBooks.Domain.Enums;
using SmartBooks.Domain.Interfaces;
using SmartBooks.Infrastructure.Persistence;

namespace SmartBooks.Infrastructure.Repositories;

public class LibroRepository : ILibroRepository
{
    private readonly SmartBookDbContext _db;
    public LibroRepository(SmartBookDbContext db) => _db = db;

    public async Task AddAsync(Libro libro)
    {
        await _db.Libros.AddAsync(libro);
    }

    public async Task<Libro?> GetByIdAsync(int id)
    {
        return await _db.Libros.FirstOrDefaultAsync(l => l.Id == id && !l.Eliminado);
    }

    public async Task<int> GetCountAsync()
    {
        return await _db.Libros.CountAsync(l => !l.Eliminado);
    }

    public IQueryable<Libro> Queryable()
    {
        return _db.Libros.Where(l => !l.Eliminado);
    }

    public async Task<bool> AnyDuplicateAsync(string nombre, string nivel, TipoLibro tipo, int? exceptId = null)
    {
        var q = _db.Libros.AsQueryable();
        if (exceptId.HasValue)
            q = q.Where(l => l.Id != exceptId.Value);

        return await q.AnyAsync(l => l.Nombre == nombre && l.Nivel == nivel && l.Tipo == tipo);
    }

    public async Task<bool> FindDuplicateAsync(string nombre, string nivel, TipoLibro tipo, int? exceptId = null)
    {
        var q = _db.Libros.AsQueryable();
        if (exceptId.HasValue)
            q = q.Where(l => l.Id != exceptId.Value);

        return await q.AnyAsync(l => l.Nombre == nombre && l.Nivel == nivel && l.Tipo == tipo);
    }

    public async Task SaveChangesAsync()
    {
        await _db.SaveChangesAsync();
    }
}
