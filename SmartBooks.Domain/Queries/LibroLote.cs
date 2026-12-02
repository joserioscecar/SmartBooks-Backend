namespace SmartBooks.Domain.Queries;

public readonly record struct LibroLote(int LibroId, int Lote);

public record PrecioLibroLote(int LibroId, int Lote, decimal ValorVentaPublico);
