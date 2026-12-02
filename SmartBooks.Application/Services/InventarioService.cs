using SmartBooks.Application.DTOs.Inventario;
using SmartBooks.Application.DTOs.Libros;
using SmartBooks.Application.Interfaces;
using SmartBooks.Domain.Interfaces;

namespace SmartBooks.Application.Services;

public class InventarioService : IInventarioService
{
    private readonly IInventarioRepository _repo;

    public InventarioService(IInventarioRepository repo)
    {
        _repo = repo;
    }




    public async Task<IEnumerable<InventarioDto>> GetLotesByLoteAsync(int? lote, int? libroId = null)
    {
        var lotes = await _repo.GetResumenAsync(lote, libroId);
        return lotes.Select(i => new InventarioDto
        {
            LibroId = i.LibroId,
            NombreLibro = i.NombreLibro,
            NivelLibro = i.NivelLibro,
            TipoLibro = i.TipoLibro.ToString(),
            CantidadIngresada = i.CantidadIngresada,
            CantidadVendida = i.CantidadVendida,
            StockDisponible = i.StockDisponible,
            Lote = i.Lote
        }).ToList();
    }


    public async Task<IEnumerable<StockDto>> GetStockGroupedAsync()
    {

        var stock = _repo.Queryable();

        var result = stock
            .SelectMany(l => l.Libro.Inventarios)
            .GroupBy(l => new { l.Libro.Nombre, l.Libro.Nivel, l.Libro.Tipo })
            .Select(g => new StockDto
            {
                Nombre = g.Key.Nombre,
                Nivel = g.Key.Nivel,
                Tipo = g.Key.Tipo.ToString(),
                StockTotal = g.Sum(l => l.StockDisponible)
            })
            .ToList();

        return result;

    }
}
