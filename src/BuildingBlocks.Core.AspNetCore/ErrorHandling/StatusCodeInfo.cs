using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.WebUtilities;

namespace BuildingBlocks.Core.AspNetCore.ErrorHandling;

/// <summary>Código e mensagem padrão (pt-BR) por status HTTP.</summary>
internal static class StatusCodeInfo
{
    /// <summary>Código do erro: o reason phrase sem espaços (404 → <c>NotFound</c>).</summary>
    public static string Code(int statusCode) => statusCode switch
    {
        StatusCodes.Status500InternalServerError => "Unexpected",
        _ => ReasonPhrases.GetReasonPhrase(statusCode).Replace(" ", string.Empty, StringComparison.Ordinal) is { Length: > 0 } code
            ? code
            : "Error",
    };

    public static string Message(int statusCode) => statusCode switch
    {
        StatusCodes.Status400BadRequest => "Requisição inválida.",
        StatusCodes.Status401Unauthorized => "Não autenticado.",
        StatusCodes.Status403Forbidden => "Acesso negado.",
        StatusCodes.Status404NotFound => "Recurso não encontrado.",
        StatusCodes.Status405MethodNotAllowed => "Método HTTP não permitido para este recurso.",
        StatusCodes.Status406NotAcceptable => "Formato de resposta não suportado.",
        StatusCodes.Status408RequestTimeout => "Tempo limite da requisição esgotado.",
        StatusCodes.Status409Conflict => "Conflito com o estado atual do recurso.",
        StatusCodes.Status413PayloadTooLarge => "Conteúdo da requisição muito grande.",
        StatusCodes.Status415UnsupportedMediaType => "Tipo de conteúdo não suportado.",
        StatusCodes.Status422UnprocessableEntity => "Não foi possível processar a requisição.",
        StatusCodes.Status429TooManyRequests => "Muitas requisições. Tente novamente mais tarde.",
        StatusCodes.Status500InternalServerError => "Ocorreu um erro inesperado. Tente novamente mais tarde.",
        StatusCodes.Status502BadGateway or StatusCodes.Status504GatewayTimeout => "Falha ao comunicar com um serviço dependente.",
        StatusCodes.Status503ServiceUnavailable => "Serviço temporariamente indisponível.",
        _ => ReasonPhrases.GetReasonPhrase(statusCode) is { Length: > 0 } phrase ? phrase : "Erro ao processar a requisição.",
    };
}
