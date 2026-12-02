using BuildingBlocks.Core.Results;

namespace BuildingBlocks.Core.Exceptions;

/// <summary>
/// Exceção base da aplicação. Carrega um ou mais <see cref="Error"/> e a <see cref="ErrorType"/>, que o
/// tratamento global de erros (<c>BuildingBlocks.Core.AspNetCore</c>) converte no status HTTP e no
/// <c>ApiResponse</c> correspondentes.
/// </summary>
/// <remarks>
/// Prefira as especializações (<see cref="NotFoundException"/>, <see cref="ValidationException"/>, ...) ou
/// <see cref="Result"/> para fluxos esperados. Exceções que não derivam de <see cref="AppException"/> viram HTTP 500.
/// </remarks>
public class AppException : Exception
{
    /// <summary>Cria a exceção com uma mensagem e uma categoria.</summary>
    public AppException(string message, ErrorType type = ErrorType.Failure, string? code = null, Exception? innerException = null)
        : this([new Error(code, message, type)], message, innerException)
    {
    }

    /// <summary>Cria a exceção a partir de um <see cref="Error"/>.</summary>
    public AppException(Error error, Exception? innerException = null)
        : this([error ?? throw new ArgumentNullException(nameof(error))], error.Message, innerException)
    {
    }

    /// <summary>Cria a exceção a partir de vários erros (a categoria é a do primeiro).</summary>
    public AppException(IEnumerable<Error> errors, Exception? innerException = null)
        : this(errors?.ToArray() ?? throw new ArgumentNullException(nameof(errors)), message: null, innerException)
    {
    }

    private AppException(Error[] errors, string? message, Exception? innerException)
        : base(message ?? BuildMessage(errors), innerException)
    {
        if (errors.Length == 0)
        {
            throw new ArgumentException("A exceção precisa de pelo menos um erro.", nameof(errors));
        }

        Errors = errors;
    }

    /// <summary>Erros associados à exceção (sempre pelo menos um).</summary>
    public IReadOnlyList<Error> Errors { get; }

    /// <summary>Categoria do erro (a do primeiro erro).</summary>
    public ErrorType Type => Errors[0].Type;

    /// <summary>Código do erro (o do primeiro erro).</summary>
    public string Code => Errors[0].Code;

    private static string BuildMessage(Error[] errors) => errors.Length switch
    {
        0 => "Erro na aplicação.",
        1 => errors[0].Message,
        _ when errors.All(e => e.Type == ErrorType.Validation) => "Um ou mais erros de validação ocorreram.",
        _ => "Um ou mais erros ocorreram.",
    };
}
