using BuildingBlocks.Core.Results;

namespace BuildingBlocks.Core.Exceptions;

/// <summary>Violação de regra de negócio com dados válidos, ex.: saldo insuficiente (HTTP 422).</summary>
public class BusinessRuleException : AppException
{
    /// <summary>Cria a exceção.</summary>
    public BusinessRuleException(string message, string? code = null)
        : base(message, ErrorType.BusinessRule, code)
    {
    }
}
