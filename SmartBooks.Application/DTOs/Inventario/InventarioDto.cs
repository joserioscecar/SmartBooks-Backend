namespace SmartBooks.Application.DTOs.Inventario;

public class InventarioDto
{
    public int LibroId { get; set; }
    public string NivelLibro { get; set; } = default!;
    public string NombreLibro { get; set; } = default!;
    public string TipoLibro { get; set; } = default!;
    public int CantidadIngresada { get; set; }
    public int CantidadVendida { get; set; }
    public int StockDisponible { get; set; }
    public int Lote { get; set; } = default!;
}
