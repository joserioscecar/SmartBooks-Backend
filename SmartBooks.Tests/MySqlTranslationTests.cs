using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using SmartBooks.Domain.Queries;
using SmartBooks.Infrastructure.Persistence;
using SmartBooks.Infrastructure.Repositories;
using Xunit;

namespace SmartBooks.Tests;

public class MySqlTranslationTests
{
    [Theory]
    [InlineData("inventario")]
    [InlineData("pares")]
    [InlineData("precios")]
    [InlineData("ventas")]
    public async Task QueriesTranslateWithProductionProviderBeforeOpeningConnection(string query)
    {
        var options = new DbContextOptionsBuilder<SmartBookDbContext>()
            .UseMySQL("Server=127.0.0.1;Database=translation_only;User=unused;Password=unused")
            .AddInterceptors(new StopBeforeConnection()).Options;
        await using var db = new SmartBookDbContext(options, new ConfigurationBuilder().Build());
        LibroLote[] pares = [new(1, 20262), new(2, 20261)];

        // EF must translate the expression before attempting to open the connection.
        // The interceptor prevents any network access; this does not execute MySQL SQL.
        await Assert.ThrowsAsync<OfflineConnectionException>(async () =>
        {
            switch (query)
            {
                case "inventario": await new InventarioRepository(db).GetResumenAsync(20262, 1); break;
                case "pares": await new InventarioRepository(db).GetParaVentaAsync(pares); break;
                case "precios": await new IngresoRepository(db).GetUltimosPreciosAsync(pares); break;
                case "ventas": await new VentaRepository(db).SearchResumenAsync(
                    new DateTime(2026, 1, 1), new DateTime(2026, 12, 31), "123", 1, "A1"); break;
            }
        });
    }

    private sealed class OfflineConnectionException : Exception { }
    private sealed class StopBeforeConnection : DbConnectionInterceptor
    {
        public override ValueTask<InterceptionResult> ConnectionOpeningAsync(
            DbConnection connection, ConnectionEventData eventData, InterceptionResult result,
            CancellationToken cancellationToken = default) => throw new OfflineConnectionException();
    }
}
