using System.Text.Json.Serialization;
using BuildingBlocks.Core.Diagnostics;
using BuildingBlocks.Core.Pagination;
using BuildingBlocks.Core.Results;

namespace BuildingBlocks.Core.Responses;

/// <summary>
/// Envelope padrão de resposta de API, usado em sucesso e em erro.
/// </summary>
/// <remarks>
/// Formato JSON:
/// <code>
/// { "success": true,  "data": { ... }, "errors": [], "traceId": "..." }
/// { "success": false, "message": "Pedido não encontrado.", "errors": [{ "code": "Order.NotFound", "message": "..." }], "traceId": "..." }
/// </code>
/// Os nomes das propriedades são fixos (<see cref="JsonPropertyNameAttribute"/>) e não dependem da configuração
/// de serialização do serviço. Use as fábricas estáticas (<see cref="Ok(string?)"/>, <see cref="Ok{T}(T, string?)"/>,
/// <see cref="Paged{T}"/>, <see cref="Fail(string, IEnumerable{ApiError}?)"/>, <see cref="FromResult(Result, string?)"/>).
/// </remarks>
public class ApiResponse
{
    /// <summary>Mensagem geral usada quando há mais de um erro de validação.</summary>
    public const string ValidationFailedMessage = "Um ou mais erros de validação ocorreram.";

    /// <summary>Mensagem geral usada quando há vários erros de tipos diferentes.</summary>
    public const string MultipleErrorsMessage = "Um ou mais erros ocorreram.";

    /// <summary>Indica se a operação foi bem-sucedida.</summary>
    [JsonPropertyName("success")]
    [JsonPropertyOrder(-10)]
    public bool Success { get; init; }

    /// <summary>Mensagem geral (opcional em sucesso; sempre presente em erro).</summary>
    [JsonPropertyName("message")]
    [JsonPropertyOrder(-9)]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Message { get; init; }

    /// <summary>Erros da operação; vazio em sucesso.</summary>
    [JsonPropertyName("errors")]
    [JsonPropertyOrder(10)]
    public IReadOnlyList<ApiError> Errors { get; init; } = [];

    /// <summary>Trace id da requisição, para correlacionar com logs e traces.</summary>
    [JsonPropertyName("traceId")]
    [JsonPropertyOrder(20)]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? TraceId { get; set; }

    /// <summary>Resposta de sucesso sem dados.</summary>
    public static ApiResponse Ok(string? message = null) =>
        new() { Success = true, Message = message, TraceId = TraceIdAccessor.Current };

    /// <summary>Resposta de sucesso com dados.</summary>
    public static ApiResponse<T> Ok<T>(T data, string? message = null) =>
        new() { Success = true, Data = data, Message = message, TraceId = TraceIdAccessor.Current };

    /// <summary>Resposta de sucesso paginada.</summary>
    public static PagedApiResponse<T> Paged<T>(PagedResult<T> page, string? message = null)
    {
        ArgumentNullException.ThrowIfNull(page);
        return new PagedApiResponse<T>
        {
            Success = true,
            Data = page.Items,
            Message = message,
            TraceId = TraceIdAccessor.Current,
            Pagination = new PaginationInfo
            {
                Page = page.Page,
                PageSize = page.PageSize,
                TotalCount = page.TotalCount,
                TotalPages = page.TotalPages,
                HasPreviousPage = page.HasPreviousPage,
                HasNextPage = page.HasNextPage,
            },
        };
    }

    /// <summary>Resposta de erro.</summary>
    public static ApiResponse Fail(string message, IEnumerable<ApiError>? errors = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(message);
        return new ApiResponse
        {
            Success = false,
            Message = message,
            Errors = errors?.ToArray() ?? [],
            TraceId = TraceIdAccessor.Current,
        };
    }

    /// <summary>Resposta de erro a partir de erros de domínio.</summary>
    public static ApiResponse Fail(IEnumerable<Error> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);
        var list = errors.ToArray();
        if (list.Length == 0)
        {
            throw new ArgumentException("Informe pelo menos um erro.", nameof(errors));
        }

        return Fail(SummarizeMessage(list), list.Select(ApiError.FromError));
    }

    /// <summary>Resposta de erro a partir de um erro de domínio.</summary>
    public static ApiResponse Fail(Error error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return Fail([error]);
    }

    /// <summary>Converte um <see cref="Result"/>: sucesso sem dados ou erro.</summary>
    public static ApiResponse FromResult(Result result, string? successMessage = null)
    {
        ArgumentNullException.ThrowIfNull(result);
        return result.IsSuccess ? Ok(successMessage) : Fail(result.Errors);
    }

    /// <summary>
    /// Converte um <see cref="Result{T}"/>: <see cref="ApiResponse{T}"/> em sucesso ou <see cref="ApiResponse"/> de erro.
    /// </summary>
    public static ApiResponse FromResult<T>(Result<T> result, string? successMessage = null)
    {
        ArgumentNullException.ThrowIfNull(result);
        return result.IsSuccess ? Ok(result.Value, successMessage) : Fail(result.Errors);
    }

    /// <summary>Mensagem geral para uma lista de erros.</summary>
    internal static string SummarizeMessage(IReadOnlyList<Error> errors) => errors switch
    {
        [var single] => single.Message,
        _ when errors.All(e => e.Type == ErrorType.Validation) => ValidationFailedMessage,
        _ => MultipleErrorsMessage,
    };
}

/// <summary>Envelope padrão de resposta de API com dados do tipo <typeparamref name="T"/>.</summary>
public class ApiResponse<T> : ApiResponse
{
    /// <summary>Dados retornados.</summary>
    [JsonPropertyName("data")]
    [JsonPropertyOrder(0)]
    public T? Data { get; init; }
}

/// <summary>Envelope padrão de resposta de API paginada.</summary>
/// <remarks>
/// <code>{ "success": true, "data": [ ... ], "pagination": { "page": 1, "pageSize": 20, "totalCount": 57, ... }, "errors": [] }</code>
/// </remarks>
public sealed class PagedApiResponse<T> : ApiResponse<IReadOnlyList<T>>
{
    /// <summary>Dados de paginação.</summary>
    [JsonPropertyName("pagination")]
    [JsonPropertyOrder(1)]
    public PaginationInfo Pagination { get; init; } = new();
}
