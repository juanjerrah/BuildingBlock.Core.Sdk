namespace BuildingBlocks.Core.Pagination;

/// <summary>
/// Parâmetros de paginação recebidos pela API (ex.: <c>?page=2&amp;pageSize=20</c>), com normalização dos limites.
/// Ambos são opcionais no binding (<c>[AsParameters]</c> em Minimal APIs, <c>[FromQuery]</c> em controllers).
/// </summary>
/// <param name="Page">Número da página (valores menores que 1 viram 1).</param>
/// <param name="PageSize">Tamanho da página (limitado a 1..<see cref="MaxPageSize"/>).</param>
public sealed record PageRequest(int Page = 1, int PageSize = PageRequest.DefaultPageSize)
{
    /// <summary>Tamanho de página usado quando nenhum é informado.</summary>
    public const int DefaultPageSize = 20;

    /// <summary>Maior tamanho de página aceito.</summary>
    public const int MaxPageSize = 100;

    /// <summary>Número da página, começando em 1.</summary>
    public int Page { get; init => field = Math.Max(1, value); } = Math.Max(1, Page);

    /// <summary>Tamanho da página, entre 1 e <see cref="MaxPageSize"/>.</summary>
    public int PageSize { get; init => field = Math.Clamp(value, 1, MaxPageSize); } = Math.Clamp(PageSize, 1, MaxPageSize);

    /// <summary>Quantidade de itens a pular.</summary>
    public int Skip => (Page - 1) * PageSize;
}
