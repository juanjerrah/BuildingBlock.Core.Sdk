using BuildingBlocks.Core.Results;

namespace BuildingBlocks.Core.Exceptions;

/// <summary>Dados de entrada inválidos (HTTP 400), com um erro por campo.</summary>
/// <remarks>
/// Se o projeto também usa FluentValidation ou <c>System.ComponentModel.DataAnnotations</c>, resolva a
/// ambiguidade de nome com um alias: <c>using ValidationException = BuildingBlocks.Core.Exceptions.ValidationException;</c>.
/// </remarks>
public class ValidationException : AppException
{
    /// <summary>Cria a exceção com um erro de validação.</summary>
    public ValidationException(string message, string? field = null, string? code = null)
        : base(Error.Validation(message, field, code))
    {
    }

    /// <summary>Cria a exceção com vários erros de validação.</summary>
    public ValidationException(IEnumerable<Error> errors)
        : base(errors)
    {
    }

    /// <summary>
    /// Cria a exceção a partir de um dicionário campo → mensagens (formato do ASP.NET Core e do FluentValidation agrupado).
    /// </summary>
    public ValidationException(IReadOnlyDictionary<string, string[]> errors)
        : base((errors ?? throw new ArgumentNullException(nameof(errors)))
            .SelectMany(kv => kv.Value.Select(message => Error.Validation(message, kv.Key))))
    {
    }
}
