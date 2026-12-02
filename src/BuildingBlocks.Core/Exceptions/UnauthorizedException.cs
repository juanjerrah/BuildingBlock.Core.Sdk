using BuildingBlocks.Core.Results;

namespace BuildingBlocks.Core.Exceptions;

/// <summary>Usuário não autenticado (HTTP 401).</summary>
public class UnauthorizedException : AppException
{
    /// <summary>Cria a exceção.</summary>
    public UnauthorizedException(string message = "Não autenticado.", string? code = null)
        : base(message, ErrorType.Unauthorized, code)
    {
    }
}
