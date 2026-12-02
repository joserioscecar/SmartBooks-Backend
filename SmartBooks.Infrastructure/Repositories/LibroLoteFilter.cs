using System.Linq.Expressions;
using SmartBooks.Domain.Queries;

namespace SmartBooks.Infrastructure.Repositories;

internal static class LibroLoteFilter
{
    public static Expression<Func<T, bool>> Create<T>(IReadOnlyCollection<LibroLote> pares)
    {
        var entity = Expression.Parameter(typeof(T), "entity");
        Expression body = Expression.Constant(false);
        foreach (var par in pares.Distinct())
        {
            var match = Expression.AndAlso(
                Expression.Equal(Expression.Property(entity, "LibroId"), Expression.Constant(par.LibroId)),
                Expression.Equal(Expression.Property(entity, "Lote"), Expression.Constant(par.Lote)));
            body = Expression.OrElse(body, match);
        }
        return Expression.Lambda<Func<T, bool>>(body, entity);
    }
}
