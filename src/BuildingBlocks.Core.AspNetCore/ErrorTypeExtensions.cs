using BuildingBlocks.Core.Results;
using Microsoft.AspNetCore.Http;

namespace BuildingBlocks.Core.AspNetCore;

/// <summary>Mapeamento de <see cref="ErrorType"/> para status HTTP.</summary>
public static class ErrorTypeExtensions
{
    /// <summary>Status HTTP correspondente à categoria do erro.</summary>
    public static int ToStatusCode(this ErrorType type) => type switch
    {
        ErrorType.Failure => StatusCodes.Status400BadRequest,
        ErrorType.Validation => StatusCodes.Status400BadRequest,
        ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
        ErrorType.Forbidden => StatusCodes.Status403Forbidden,
        ErrorType.NotFound => StatusCodes.Status404NotFound,
        ErrorType.Conflict => StatusCodes.Status409Conflict,
        ErrorType.BusinessRule => StatusCodes.Status422UnprocessableEntity,
        _ => StatusCodes.Status500InternalServerError,
    };
}
