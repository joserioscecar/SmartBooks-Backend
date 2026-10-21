namespace SmartBooks.Application.DTOs.Ventas
{
    public class VentaItemDto
    {
        public int LibroId { get; set; }
        public string NombreLibro { get; set; } = string.Empty;
        public string Nivel { get; set; } = string.Empty;
        public int Lote { get; set; }
        public int Cantidad { get; set; }
        public decimal PrecioUnitario { get; set; }
        public decimal Subtotal { get; set; }
    }
}