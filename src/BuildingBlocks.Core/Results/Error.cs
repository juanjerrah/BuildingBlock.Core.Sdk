namespace BuildingBlocks.Core.Results;

/// <summary>
/// Erro de domínio/aplicação: um código estável para máquinas, uma mensagem para pessoas e uma categoria.
/// </summary>
/// <remarks>
/// Use códigos estáveis e específicos (ex.: <c>Order.NotFound</c>, <c>Customer.EmailAlreadyExists</c>):
/// os clientes da API podem tomar decisões com base neles. Quando omitido, o código é o nome do <see cref="ErrorType"/>.
/// </remarks>
#pragma warning disable CA1716 // "Error" é palavra reservada no VB; o pacote é voltado a C# e o nome é o idiomático do Result pattern.
public sealed record Error
#pragma warning restore CA1716
{
    /// <summary>Cria um erro.</summary>
    /// <param name="code">Código estável do erro. Quando vazio, usa o nome do <paramref name="type"/>.</param>
    /// <param name="message">Mensagem descritiva.</param>
    /// <param name="type">Categoria do erro.</param>
    /// <param name="field">Campo relacionado (erros de validação).</param>
    public Error(string? code, string message, ErrorType type = ErrorType.Failure, string? field = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(message);
        Code = string.IsNullOrWhiteSpace(code) ? type.ToString() : code;
        Message = message;
        Type = type;
        Field = field;
    }

    /// <summary>Código estável do erro (ex.: <c>Order.NotFound</c>).</summary>
    public string Code { get; }

    /// <summary>Mensagem descritiva.</summary>
    public string Message { get; }

    /// <summary>Categoria do erro.</summary>
    public ErrorType Type { get; }

    /// <summary>Campo relacionado ao erro, quando houver (ex.: <c>Email</c>).</summary>
    public string? Field { get; }

    /// <summary>Falha genérica (HTTP 400).</summary>
    public static Error Failure(string message, string? code = null) => new(code, message, ErrorType.Failure);

    /// <summary>Erro de validação de um campo (HTTP 400).</summary>
    public static Error Validation(string message, string? field = null, string? code = null) =>
        new(code, message, ErrorType.Validation, field);

    /// <summary>Recurso não encontrado (HTTP 404).</summary>
    public static Error NotFound(string message, string? code = null) => new(code, message, ErrorType.NotFound);

    /// <summary>Conflito com o estado atual (HTTP 409).</summary>
    public static Error Conflict(string message, string? code = null) => new(code, message, ErrorType.Conflict);

    /// <summary>Violação de regra de negócio (HTTP 422).</summary>
    public static Error BusinessRule(string message, string? code = null) => new(code, message, ErrorType.BusinessRule);

    /// <summary>Não autenticado (HTTP 401).</summary>
    public static Error Unauthorized(string message = "Não autenticado.", string? code = null) =>
        new(code, message, ErrorType.Unauthorized);

    /// <summary>Sem permissão (HTTP 403).</summary>
    public static Error Forbidden(string message = "Acesso negado.", string? code = null) =>
        new(code, message, ErrorType.Forbidden);

    /// <summary>Erro inesperado (HTTP 500).</summary>
    public static Error Unexpected(string message = "Ocorreu um erro inesperado.", string? code = null) =>
        new(code, message, ErrorType.Unexpected);

    /// <inheritdoc />
    public override string ToString() => Field is null ? $"{Code}: {Message}" : $"{Code} ({Field}): {Message}";
}
