using BuildingBlocks.Core.Results;

namespace BuildingBlocks.Core.Exceptions;

/// <summary>Usuário autenticado, mas sem permissão para a operação (HTTP 403).</summary>
public class ForbiddenException : AppException
{
    /// <summary>Cria a exceção.</summary>
    public ForbiddenException(string message = "Acesso negado.", string? code = null)
        : base(message, ErrorType.Forbidden, code)
    {
    }
}
