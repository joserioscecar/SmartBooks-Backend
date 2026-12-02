using System.Data.Common;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using SmartBooks.Application.DTOs.Ventas;
using SmartBooks.Application.Interfaces;
using SmartBooks.Application.Services;
using SmartBooks.Domain.Entities;
using SmartBooks.Domain.Exceptions;
using SmartBooks.Domain.Queries;
using SmartBooks.Infrastructure.Persistence;
using SmartBooks.Infrastructure.Repositories;
using Xunit;

namespace SmartBooks.Tests;

public class QueryRegressionTests
{
    [Fact]
    public async Task Inventario_UsesOneQuery_WithTotalsZeroesAndFilters()
    {
        await using var fixture = await Fixture.CreateAsync();
        var db = fixture.Db;
        db.Ingresos.AddRange(
            new Ingreso { LibroId = 1, Lote = 20262, Unidades = 10 },
            new Ingreso { LibroId = 1, Lote = 20262, Unidades = 5 },
            new Ingreso { LibroId = 1, Lote = 20261, Unidades = 99 });
        db.Ventas.Add(new Venta
        {
            NumeroRecibo = "test", ClienteId = 1, UsuarioId = 1,
            Items = [new VentaItem { LibroId = 1, Lote = 20262, Cantidad = 3 }]
        });
        db.Libros.Find(3)!.Eliminado = true;
        await db.SaveChangesAsync();
        fixture.Commands.Reset();

        var service = new InventarioService(new InventarioRepository(db));
        var result = (await service.GetLotesByLoteAsync(20262)).ToList();

        Assert.Equal(1, fixture.Commands.Selects);
        Assert.Equal(2, result.Count);
        Assert.Equal(15, result.Single(x => x.LibroId == 1).CantidadIngresada);
        Assert.Equal(3, result.Single(x => x.LibroId == 1).CantidadVendida);
        Assert.Equal(0, result.Single(x => x.LibroId == 2).CantidadIngresada);
        Assert.Equal(0, result.Single(x => x.LibroId == 2).CantidadVendida);
        var filtered = Assert.Single(await service.GetLotesByLoteAsync(20262, 1));
        Assert.Equal(1, filtered.LibroId);
        Assert.Empty(await service.GetLotesByLoteAsync(20992));
    }

    [Fact]
    public async Task Precios_SelectLatestDateThenId_AndOnlyRequestedPairs()
    {
        await using var fixture = await Fixture.CreateAsync();
        var fecha = new DateTime(2026, 1, 1);
        fixture.Db.Ingresos.AddRange(
            new Ingreso { LibroId = 1, Lote = 20262, Fecha = fecha, ValorVentaPublico = 10 },
            new Ingreso { LibroId = 1, Lote = 20262, Fecha = fecha.AddDays(1), ValorVentaPublico = 20 },
            new Ingreso { LibroId = 1, Lote = 20262, Fecha = fecha.AddDays(1), ValorVentaPublico = 30 },
            new Ingreso { LibroId = 2, Lote = 20262, Fecha = fecha, ValorVentaPublico = 999 });
        await fixture.Db.SaveChangesAsync();
        fixture.Commands.Reset();

        var result = await new IngresoRepository(fixture.Db)
            .GetUltimosPreciosAsync([new(1, 20262), new(2, 20261)]);

        Assert.Equal(30m, Assert.Single(result).ValorVentaPublico);
        Assert.Equal(1, fixture.Commands.Selects);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(12)]
    public async Task Venta_ReadCountDoesNotGrowWithItems(int count)
    {
        await using var fixture = await Fixture.CreateAsync(count);
        await fixture.SeedPricesAsync(count);
        fixture.Commands.Reset();

        var result = await fixture.Service().CreateVentaAsync(Request(
            Enumerable.Range(1, count).Select(id => Item(id, 1)).ToArray()), 1);

        Assert.Equal(5, fixture.Commands.Selects);
        Assert.Equal(count * 25m, result.Total);
        fixture.Db.ChangeTracker.Clear();
        Assert.Equal(count, await fixture.Db.VentaItems.CountAsync());
        Assert.All(await fixture.Db.Inventarios.ToListAsync(), i => Assert.Equal(9, i.StockDisponible));
    }

    [Fact]
    public async Task Venta_GroupsRepeatedPairsBeforeValidatingAndSaving()
    {
        await using var fixture = await Fixture.CreateAsync();
        await fixture.SeedPricesAsync(3);
        var result = await fixture.Service().CreateVentaAsync(Request(Item(1, 2), Item(1, 3)), 1);
        Assert.Equal(125m, result.Total);
        var item = Assert.Single(await fixture.Db.VentaItems.ToListAsync());
        Assert.Equal(5, item.Cantidad);
        Assert.Equal(5, (await fixture.Db.Inventarios.SingleAsync(i => i.LibroId == 1)).StockDisponible);
    }

    [Theory]
    [InlineData(6, 5)]
    [InlineData(-1, 2)]
    public async Task Venta_RejectsInvalidCombinedQuantitiesWithoutChanges(int first, int second)
    {
        await using var fixture = await Fixture.CreateAsync();
        await fixture.SeedPricesAsync(3);
        await Assert.ThrowsAsync<RuleBusinessException>(() =>
            fixture.Service().CreateVentaAsync(Request(Item(1, first), Item(1, second)), 1));
        Assert.False(fixture.Db.ChangeTracker.HasChanges());
        Assert.Empty(await fixture.Db.Ventas.ToListAsync());
        Assert.Equal(10, (await fixture.Db.Inventarios.SingleAsync(i => i.LibroId == 1)).StockDisponible);
    }

    [Fact]
    public async Task Venta_InvalidLaterItemDoesNotModifyEarlierStock()
    {
        await using var fixture = await Fixture.CreateAsync();
        await fixture.SeedPricesAsync(1);
        await Assert.ThrowsAsync<ArgumentException>(() =>
            fixture.Service().CreateVentaAsync(Request(Item(1, 2), Item(2, 2)), 1));
        Assert.False(fixture.Db.ChangeTracker.HasChanges());
        Assert.Empty(await fixture.Db.Ventas.ToListAsync());
        Assert.All(await fixture.Db.Inventarios.ToListAsync(), i => Assert.Equal(10, i.StockDisponible));
    }

    [Fact]
    public async Task Venta_FailedWriteRollsBackSaleAndStock()
    {
        await using var fixture = await Fixture.CreateAsync();
        await fixture.SeedPricesAsync(3);
        fixture.Commands.FailSaleItems = true;
        await Assert.ThrowsAsync<DbUpdateException>(() =>
            fixture.Service().CreateVentaAsync(Request(Item(1, 2)), 1));
        fixture.Commands.FailSaleItems = false;
        fixture.Db.ChangeTracker.Clear();
        Assert.Empty(await fixture.Db.Ventas.ToListAsync());
        Assert.Empty(await fixture.Db.VentaItems.ToListAsync());
        Assert.Equal(10, (await fixture.Db.Inventarios.SingleAsync(i => i.LibroId == 1)).StockDisponible);
    }

    [Fact]
    public async Task ConcurrentStockChangePreventsSaleAndPreservesOtherWriter()
    {
        await using var fixture = await Fixture.CreateAsync();
        await fixture.SeedPricesAsync(3);
        await new InventarioRepository(fixture.Db).GetParaVentaAsync([new(1, 20262)]);
        await using (var other = fixture.NewContext())
        {
            var stock = await other.Inventarios.SingleAsync(i => i.LibroId == 1);
            stock.StockDisponible = 8;
            await other.SaveChangesAsync();
        }
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() =>
            fixture.Service().CreateVentaAsync(Request(Item(1, 2)), 1));
        fixture.Db.ChangeTracker.Clear();
        Assert.Empty(await fixture.Db.Ventas.ToListAsync());
        Assert.Equal(8, (await fixture.Db.Inventarios.SingleAsync(i => i.LibroId == 1)).StockDisponible);
    }

    [Fact]
    public async Task VentaSearch_ProjectsSummaryAndKeepsFilters()
    {
        await using var fixture = await Fixture.CreateAsync();
        await fixture.SeedPricesAsync(3);
        await fixture.Service().CreateVentaAsync(Request(Item(1, 2)), 1);
        fixture.Commands.Reset();
        var matches = await fixture.Service().SearchAsync(new VentaFilterDto
        {
            Cliente = "123", Libro = 1, Nivel = "A1", Desde = new DateTime(2000, 1, 1),
            Hasta = new DateTime(2100, 1, 1)
        });
        Assert.Equal("Cliente", Assert.Single(matches).ClienteNombre);
        Assert.Equal(1, fixture.Commands.Selects);
        // Details are used for EXISTS filtering, not loaded as result columns.
        Assert.DoesNotContain("PrecioUnitario", fixture.Commands.LastSelect);
        Assert.Empty(await fixture.Service().SearchAsync(new VentaFilterDto { Libro = 999 }));
    }

    private static CreateVentaItemDto Item(int id, int cantidad) => new() { LibroId = id, Lote = 20262, Cantidad = cantidad };
    private static CreateVentaDto Request(params CreateVentaItemDto[] items) => new() { IdentificacionCliente = "123", Items = items.ToList() };

    private sealed class Fixture : IAsyncDisposable
    {
        private readonly SqliteConnection _connection = new("Data Source=:memory:");
        public CommandCounter Commands { get; } = new();
        private readonly IConfiguration _config = new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["Dominio"] = "example.test", ["EnviarFactura"] = "false" }).Build();
        public SmartBookDbContext Db { get; private set; } = null!;
        public SmartBookDbContext NewContext() => new(new DbContextOptionsBuilder<SmartBookDbContext>()
            .UseSqlite(_connection).AddInterceptors(Commands).Options, _config);
        public static async Task<Fixture> CreateAsync(int count = 3)
        {
            var fixture = new Fixture();
            await fixture._connection.OpenAsync();
            fixture.Db = fixture.NewContext();
            await fixture.Db.Database.EnsureCreatedAsync();
            fixture.Db.Clientes.Add(new Cliente { Id = 1, Identificacion = "123", Nombres = "Cliente", Email = "cliente@example.test", Celular = "123" });
            foreach (var id in Enumerable.Range(1, count))
            {
                fixture.Db.Libros.Add(new Libro { Id = id, Nombre = $"Libro {id}", Nivel = "A1" });
                fixture.Db.Inventarios.Add(new Inventario { LibroId = id, Lote = 20262, StockDisponible = 10 });
            }
            await fixture.Db.SaveChangesAsync();
            fixture.Db.ChangeTracker.Clear();
            return fixture;
        }
        public async Task SeedPricesAsync(int count)
        {
            foreach (var id in Enumerable.Range(1, count))
                Db.Ingresos.Add(new Ingreso { LibroId = id, Lote = 20262, Unidades = 10, ValorVentaPublico = 25 });
            await Db.SaveChangesAsync();
            Db.ChangeTracker.Clear();
        }
        public VentaService Service() => new(new VentaRepository(Db), new ClienteRepository(Db),
            new UsuarioRepository(Db), new IngresoRepository(Db), new InventarioRepository(Db),
            null!, null!, _config);
        public async ValueTask DisposeAsync() { await Db.DisposeAsync(); await _connection.DisposeAsync(); }
    }

    private sealed class CommandCounter : DbCommandInterceptor
    {
        public int Selects { get; private set; }
        public string LastSelect { get; private set; } = string.Empty;
        public bool FailSaleItems { get; set; }
        public void Reset() { Selects = 0; LastSelect = string.Empty; }
        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
        {
            if (command.CommandText.TrimStart().StartsWith("SELECT", StringComparison.OrdinalIgnoreCase))
            { Selects++; LastSelect = command.CommandText; }
            if (FailSaleItems && command.CommandText.Contains("INSERT INTO \"VentaItems\""))
                throw new InvalidOperationException("Simulated failure writing sale items");
            return ValueTask.FromResult(result);
        }
    }
}
