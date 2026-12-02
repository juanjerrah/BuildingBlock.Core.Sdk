using System.Diagnostics.CodeAnalysis;
using BuildingBlocks.Core.Pagination;

namespace BuildingBlocks.Core.Extensions;

/// <summary>Extensions para coleções e <see cref="IEnumerable{T}"/>.</summary>
public static class CollectionExtensions
{
    /// <summary>Indica se a coleção é nula ou não tem itens.</summary>
    public static bool IsNullOrEmpty<T>([NotNullWhen(false)] this IEnumerable<T>? source) =>
        source is null || (source.TryGetNonEnumeratedCount(out var count) ? count == 0 : !source.Any());

    /// <summary>Indica se a coleção tem pelo menos um item.</summary>
    public static bool HasItems<T>([NotNullWhen(true)] this IEnumerable<T>? source) => !source.IsNullOrEmpty();

    /// <summary>Retorna uma sequência vazia quando a coleção é nula.</summary>
    public static IEnumerable<T> EmptyIfNull<T>(this IEnumerable<T>? source) => source ?? [];

    /// <summary>Remove os itens nulos.</summary>
    public static IEnumerable<T> WhereNotNull<T>(this IEnumerable<T?> source)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(source);
        return source.Where(item => item is not null)!;
    }

    /// <summary>Remove os itens nulos.</summary>
    public static IEnumerable<T> WhereNotNull<T>(this IEnumerable<T?> source)
        where T : struct
    {
        ArgumentNullException.ThrowIfNull(source);
        return source.Where(item => item.HasValue).Select(item => item!.Value);
    }

    /// <summary>Aplica o filtro apenas se <paramref name="condition"/> for verdadeira.</summary>
    public static IEnumerable<T> WhereIf<T>(this IEnumerable<T> source, bool condition, Func<T, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(predicate);
        return condition ? source.Where(predicate) : source;
    }

    /// <summary>Junta os itens em uma string. Ex.: <c>[1, 2, 3].JoinToString()</c> → <c>"1, 2, 3"</c>.</summary>
    public static string JoinToString<T>(this IEnumerable<T> source, string separator = ", ")
    {
        ArgumentNullException.ThrowIfNull(source);
        return string.Join(separator, source);
    }

    /// <summary>Pagina uma coleção em memória.</summary>
    public static PagedResult<T> ToPagedResult<T>(this IEnumerable<T> source, int page, int pageSize)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentOutOfRangeException.ThrowIfLessThan(page, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(pageSize, 1);

        var list = source as IReadOnlyCollection<T> ?? source.ToList();
        var items = list.Skip((page - 1) * pageSize).Take(pageSize).ToArray();
        return new PagedResult<T>(items, page, pageSize, list.Count);
    }

    /// <summary>Pagina uma coleção em memória.</summary>
    public static PagedResult<T> ToPagedResult<T>(this IEnumerable<T> source, PageRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return source.ToPagedResult(request.Page, request.PageSize);
    }

    /// <summary>
    /// Monta a página a partir dos itens já paginados e do total (ex.: após <c>CountAsync</c>/<c>ToListAsync</c> do EF Core).
    /// </summary>
    public static PagedResult<T> ToPagedResult<T>(this IReadOnlyList<T> pageItems, PageRequest request, int totalCount)
    {
        ArgumentNullException.ThrowIfNull(request);
        return new PagedResult<T>(pageItems, request.Page, request.PageSize, totalCount);
    }
}
