namespace BuildingBlocks.Core.Pagination;

/// <summary>Uma página de itens e os dados de paginação.</summary>
/// <typeparam name="T">Tipo dos itens.</typeparam>
public sealed class PagedResult<T>
{
    /// <summary>Cria uma página.</summary>
    /// <param name="items">Itens da página.</param>
    /// <param name="page">Número da página, começando em 1.</param>
    /// <param name="pageSize">Tamanho da página.</param>
    /// <param name="totalCount">Total de itens em todas as páginas.</param>
    public PagedResult(IReadOnlyList<T> items, int page, int pageSize, int totalCount)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentOutOfRangeException.ThrowIfLessThan(page, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(pageSize, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(totalCount);

        Items = items;
        Page = page;
        PageSize = pageSize;
        TotalCount = totalCount;
    }

    /// <summary>Itens da página.</summary>
    public IReadOnlyList<T> Items { get; }

    /// <summary>Número da página, começando em 1.</summary>
    public int Page { get; }

    /// <summary>Tamanho da página.</summary>
    public int PageSize { get; }

    /// <summary>Total de itens em todas as páginas.</summary>
    public int TotalCount { get; }

    /// <summary>Total de páginas.</summary>
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);

    /// <summary>Indica se existe página anterior.</summary>
    public bool HasPreviousPage => Page > 1;

    /// <summary>Indica se existe próxima página.</summary>
    public bool HasNextPage => Page < TotalPages;

    /// <summary>Converte os itens (ex.: entidade → DTO) mantendo a paginação.</summary>
    public PagedResult<TOut> Map<TOut>(Func<T, TOut> map)
    {
        ArgumentNullException.ThrowIfNull(map);
        return new PagedResult<TOut>(Items.Select(map).ToArray(), Page, PageSize, TotalCount);
    }
}
