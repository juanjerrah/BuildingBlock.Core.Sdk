using System.Text.Json.Serialization;

namespace BuildingBlocks.Core.Responses;

/// <summary>Dados de paginação de um <see cref="PagedApiResponse{T}"/>.</summary>
public sealed record PaginationInfo
{
    /// <summary>Número da página, começando em 1.</summary>
    [JsonPropertyName("page")]
    public int Page { get; init; }

    /// <summary>Tamanho da página.</summary>
    [JsonPropertyName("pageSize")]
    public int PageSize { get; init; }

    /// <summary>Total de itens.</summary>
    [JsonPropertyName("totalCount")]
    public int TotalCount { get; init; }

    /// <summary>Total de páginas.</summary>
    [JsonPropertyName("totalPages")]
    public int TotalPages { get; init; }

    /// <summary>Indica se existe página anterior.</summary>
    [JsonPropertyName("hasPreviousPage")]
    public bool HasPreviousPage { get; init; }

    /// <summary>Indica se existe próxima página.</summary>
    [JsonPropertyName("hasNextPage")]
    public bool HasNextPage { get; init; }
}
