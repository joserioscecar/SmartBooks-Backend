namespace SmartBooks.Domain.Queries;

public class VentaResumen
{
    public int Id { get; init; }
    public string NumeroRecibo { get; init; } = string.Empty;
    public string? NumeroComprobante { get; init; }
    public decimal Total { get; init; }
    public DateTime Fecha { get; init; }
    public string ClienteNombre { get; init; } = string.Empty;
}
