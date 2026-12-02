using BuildingBlocks.Core.AspNetCore.ErrorHandling;
using BuildingBlocks.Core.Responses;

namespace BuildingBlocks.Core.AspNetCore;

/// <summary>Status HTTP e corpo de uma resposta de erro.</summary>
/// <param name="StatusCode">Status HTTP.</param>
/// <param name="Body">Corpo no formato padrão.</param>
public sealed record ErrorResponse(int StatusCode, ApiResponse Body)
{
    /// <summary>Cria uma resposta de erro com um único erro; o código padrão deriva do status (ex.: 404 → <c>NotFound</c>).</summary>
    public static ErrorResponse Create(int statusCode, string message, string? code = null) =>
        new(statusCode, ApiResponse.Fail(message, [new ApiError(code ?? StatusCodeInfo.Code(statusCode), message)]));
}
