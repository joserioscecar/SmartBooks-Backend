namespace SmartBooks.Application.DTOs.Ventas
{
    public class VentaFilterDto
    {
        public DateTime? Desde { get; set; }
        public DateTime? Hasta { get; set; }
        public string? Cliente { get; set; }
        public int? Libro { get; set; }
        public string? Nivel { get; set; }
    }
}