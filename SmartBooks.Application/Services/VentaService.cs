using Microsoft.Extensions.Configuration;
using SmartBooks.Application.DTOs.Ventas;
using SmartBooks.Application.Interfaces;
using SmartBooks.Domain;
using SmartBooks.Domain.Entities;
using SmartBooks.Domain.Exceptions;
using SmartBooks.Domain.Interfaces;
using SmartBooks.Domain.Queries;

namespace SmartBooks.Application.Services;

public class VentaService : IVentaService
{
    private readonly IVentaRepository _ventaRepo;
    private readonly IClienteRepository _clienteRepo;
    private readonly IUsuarioRepository _usuarioRepo;
    private readonly IIngresoRepository _ingresoRepo;
    private readonly IInventarioRepository _inventarioRepo;
    private readonly IPdfGenerator _pdf;
    private readonly IEmailService _email;
    private readonly IConfiguration _configuration;

    public VentaService(
        IVentaRepository ventaRepo,
        IClienteRepository clienteRepo,
        IUsuarioRepository usuarioRepo,
        IIngresoRepository ingresoRepo,
        IInventarioRepository inventarioRepo,
        IPdfGenerator pdf,
        IEmailService email,
        IConfiguration configuration
        )
    {
        _ventaRepo = ventaRepo;
        _clienteRepo = clienteRepo;
        _usuarioRepo = usuarioRepo;
        _ingresoRepo = ingresoRepo;
        _inventarioRepo = inventarioRepo;
        _pdf = pdf;
        _email = email;

        _configuration = configuration;
    }

    private async Task<string> GenerarNumeroReciboAsync()
    {
        int count = await _ventaRepo.CountAsync();
        int next = count + 1;
        return $"FAC-{ColombiaDateTime.Now.Year}-{next:D6}";
    }

    private static DateTime FechaColombia()
    {
        return ColombiaDateTime.Now;
    }

    public async Task<VentaResultDto> CreateVentaAsync(CreateVentaDto dto, int usuarioId)
    {

        var usuario = await _usuarioRepo.GetByIdAsync(usuarioId);
        if (usuario is null)
            throw new UnauthorizedAccessException("Usuario no válido.");

        var cliente = await _clienteRepo.GetByIdentificacionAsync(dto.IdentificacionCliente);
        if (cliente is null)
            throw new RuleBusinessException("Cliente no existe.");

        if (dto.Items == null || dto.Items.Count == 0)
            throw new RuleBusinessException("Debe incluir al menos un libro.");

        if (dto.Items.Any(i => i.Cantidad <= 0))
            throw new RuleBusinessException("Cantidad inválida.");

        var items = dto.Items.GroupBy(i => new LibroLote(i.LibroId, i.Lote))
            .Select(g => new { Par = g.Key, Cantidad = g.Sum(i => i.Cantidad) }).ToList();
        var pares = items.Select(i => i.Par).ToArray();
        var inventarios = (await _inventarioRepo.GetParaVentaAsync(pares))
            .GroupBy(i => new LibroLote(i.LibroId, i.Lote))
            .ToDictionary(g => g.Key, g => g.First());
        var precios = (await _ingresoRepo.GetUltimosPreciosAsync(pares))
            .ToDictionary(p => new LibroLote(p.LibroId, p.Lote), p => p.ValorVentaPublico);

        // Validate every item before modifying tracked stock.
        foreach (var item in items)
        {
            if (!inventarios.TryGetValue(item.Par, out var inventario))
                throw new RuleBusinessException($"No existe lote '{item.Par.Lote}' para el libro {item.Par.LibroId}.");
            if (inventario.StockDisponible < item.Cantidad)
                throw new RuleBusinessException($"Stock insuficiente en lote {inventario.Lote}.");
            if (!precios.TryGetValue(item.Par, out var precio) || precio <= 0)
                throw new ArgumentException($"No existe ingreso registrado con precio válido para el lote {inventario.Lote}.");
        }

        var venta = new Venta
        {
            NumeroRecibo = await GenerarNumeroReciboAsync(),
            NumeroComprobante = dto.NumeroComprobante,
            ClienteId = cliente.Id,
            UsuarioId = usuario.Id,
            Observaciones = dto.Observaciones,
            Fecha = FechaColombia()
        };

        foreach (var item in items)
        {
            var inventario = inventarios[item.Par];
            var precio = precios[item.Par];
            inventario.StockDisponible -= item.Cantidad;
            venta.Total += precio * item.Cantidad;
            venta.Items.Add(new VentaItem
            {
                LibroId = item.Par.LibroId,
                Lote = item.Par.Lote,
                Cantidad = item.Cantidad,
                PrecioUnitario = precio
            });
        }

        // A single SaveChanges commits stock, sale and items atomically.
        await _ventaRepo.AddAsync(venta);
        await _ventaRepo.SaveChangesAsync();

        if (_configuration.GetValue<bool>("EnviarFactura"))
        {
            var ventaCompleta = await _ventaRepo.GetByIdWithDetailsAsync(venta.Id);
            if (ventaCompleta != null)
            {
                var pdfBytes = _pdf.GenerarFacturaPdf(ventaCompleta);
                await _email.SendEmailWithAttachmentAsync(
                    cliente.Email,
                    $"Factura - {ventaCompleta.NumeroRecibo}",
                    "<p>Gracias por su compra.</p>",
                    pdfBytes,
                    $"Factura_{ventaCompleta.NumeroRecibo}.pdf");
            }
        }

        return new VentaResultDto
        {
            Id = venta.Id,
            NumeroRecibo = venta.NumeroRecibo,
            NumeroComprobante = venta.NumeroComprobante,
            Total = venta.Total,
            Fecha = venta.Fecha,
            ClienteNombre = cliente.Nombres
        };
    }

    public async Task<VentaDetalleDto?> GetByIdAsync(int id)
    {
        var v = await _ventaRepo.GetByIdWithDetailsAsync(id);
        if (v == null) return null;

        return new VentaDetalleDto
        {
            Id = v.Id,
            NumeroRecibo = v.NumeroRecibo,
            NumeroComprobante = v.NumeroComprobante,
            Total = v.Total,
            Fecha = v.Fecha,
            ClienteNombre = v.Cliente.Nombres,
            Items = v.Items.Select(i => new VentaItemDto
            {
                LibroId = i.LibroId,
                NombreLibro = i.Libro.Nombre,
                Nivel = i.Libro.Nivel,
                Lote = i.Lote,
                Cantidad = i.Cantidad,
                PrecioUnitario = i.PrecioUnitario,
                Subtotal = i.Subtotal
            }).ToList()
        };
    }

    public async Task<IEnumerable<VentaListDto>> SearchAsync(VentaFilterDto filtro)
    {
        var list = await _ventaRepo.SearchResumenAsync(
            filtro.Desde, filtro.Hasta, filtro.Cliente, filtro.Libro, filtro.Nivel);
        return list.Select(v => new VentaListDto
        {
            Id = v.Id,
            NumeroRecibo = v.NumeroRecibo,
            NumeroComprobante = v.NumeroComprobante,
            Total = v.Total,
            Fecha = v.Fecha,
            ClienteNombre = v.ClienteNombre
        }).ToList();
    }
}