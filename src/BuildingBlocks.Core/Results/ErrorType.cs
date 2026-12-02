namespace BuildingBlocks.Core.Results;

/// <summary>
/// Categoria de um <see cref="Error"/>. Define como o erro é tratado e, em APIs, qual status HTTP é retornado.
/// </summary>
public enum ErrorType
{
    /// <summary>Falha genérica da operação (HTTP 400).</summary>
    Failure,

    /// <summary>Dados de entrada inválidos (HTTP 400).</summary>
    Validation,

    /// <summary>Recurso não encontrado (HTTP 404).</summary>
    NotFound,

    /// <summary>Conflito com o estado atual do recurso, ex.: registro duplicado (HTTP 409).</summary>
    Conflict,

    /// <summary>Violação de regra de negócio com dados válidos (HTTP 422).</summary>
    BusinessRule,

    /// <summary>Usuário não autenticado (HTTP 401).</summary>
    Unauthorized,

    /// <summary>Usuário autenticado sem permissão (HTTP 403).</summary>
    Forbidden,

    /// <summary>Erro inesperado/técnico (HTTP 500).</summary>
    Unexpected,
}
