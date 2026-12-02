using SmartBooks.Domain.Enums;

namespace SmartBooks.Domain.Queries;

public class InventarioResumen
{
    public int LibroId { get; init; }
    public string NombreLibro { get; init; } = string.Empty;
    public string NivelLibro { get; init; } = string.Empty;
    public TipoLibro TipoLibro { get; init; }
    public int Lote { get; init; }
    public int StockDisponible { get; init; }
    public int CantidadIngresada { get; init; }
    public int CantidadVendida { get; init; }
}
