namespace SmartBooks.Application.DTOs.Libros;

public class LibroDetalleDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Nivel { get; set; } = string.Empty;
    public string Tipo { get; set; } = string.Empty;
    public int Lote { get; set; }
    public int StockTotal { get; set; }
    public decimal ValorCompa { get; set; }
    public decimal ValorVentaPulico { get; set; }
}
