using System.Linq.Expressions;
using BuildingBlocks.Core.Pagination;

namespace BuildingBlocks.Core.Extensions;

/// <summary>Extensions para <see cref="IQueryable{T}"/> (EF Core e outros providers LINQ).</summary>
public static class QueryableExtensions
{
    /// <summary>
    /// Aplica o filtro apenas se <paramref name="condition"/> for verdadeira. Útil para filtros opcionais:
    /// <c>query.WhereIf(name.HasValue(), p =&gt; p.Name.Contains(name!))</c>.
    /// </summary>
    public static IQueryable<T> WhereIf<T>(this IQueryable<T> source, bool condition, Expression<Func<T, bool>> predicate)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(predicate);
        return condition ? source.Where(predicate) : source;
    }

    /// <summary>Aplica <c>Skip</c>/<c>Take</c> da página. Ordene a consulta antes para resultados estáveis.</summary>
    public static IQueryable<T> Paginate<T>(this IQueryable<T> source, PageRequest request)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(request);
        return source.Skip(request.Skip).Take(request.PageSize);
    }

    /// <summary>
    /// Executa a contagem e a consulta paginada de forma síncrona. Com EF Core, prefira a versão assíncrona:
    /// <code>
    /// var total = await query.CountAsync(ct);
    /// var items = await query.Paginate(request).ToListAsync(ct);
    /// return items.ToPagedResult(request, total);
    /// </code>
    /// </summary>
    public static PagedResult<T> ToPagedResult<T>(this IQueryable<T> source, PageRequest request)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(request);
        var total = source.Count();
        var items = source.Paginate(request).ToList();
        return new PagedResult<T>(items, request.Page, request.PageSize, total);
    }
}
