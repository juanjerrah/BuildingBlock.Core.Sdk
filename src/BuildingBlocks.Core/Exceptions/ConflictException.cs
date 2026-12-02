using BuildingBlocks.Core.Results;

namespace BuildingBlocks.Core.Exceptions;

/// <summary>Conflito com o estado atual do recurso, ex.: registro duplicado ou concorrência (HTTP 409).</summary>
public class ConflictException : AppException
{
    /// <summary>Cria a exceção.</summary>
    public ConflictException(string message, string? code = null, Exception? innerException = null)
        : base(message, ErrorType.Conflict, code, innerException)
    {
    }
}
