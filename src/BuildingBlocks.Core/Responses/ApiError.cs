using System.Text.Json.Serialization;
using BuildingBlocks.Core.Results;

namespace BuildingBlocks.Core.Responses;

/// <summary>Um erro dentro de um <see cref="ApiResponse"/>.</summary>
/// <param name="Code">Código estável do erro (ex.: <c>Order.NotFound</c>, <c>Validation</c>).</param>
/// <param name="Message">Mensagem descritiva.</param>
/// <param name="Field">Campo relacionado, em erros de validação.</param>
public sealed record ApiError(
    [property: JsonPropertyName("code")] string Code,
    [property: JsonPropertyName("message")] string Message,
    [property: JsonPropertyName("field"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Field = null)
{
    /// <summary>Informação técnica adicional (ex.: stack trace, apenas em desenvolvimento).</summary>
    [JsonPropertyName("detail")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Detail { get; init; }

    /// <summary>Converte um <see cref="Error"/> de domínio.</summary>
    public static ApiError FromError(Error error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return new ApiError(error.Code, error.Message, error.Field);
    }
}
