using BuildingBlocks.Core.AspNetCore.ErrorHandling;
using BuildingBlocks.Core.Exceptions;
using BuildingBlocks.Core.Responses;
using BuildingBlocks.Core.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace BuildingBlocks.Core.AspNetCore;

/// <summary>Configuração do tratamento global de erros (<c>AddApiErrorHandling</c>).</summary>
public sealed class ApiErrorHandlingOptions
{
    private readonly Dictionary<Type, Func<Exception, ErrorResponse>> _mappings = [];

    /// <summary>Cria as opções com os mapeamentos padrão.</summary>
    public ApiErrorHandlingOptions()
    {
        Map<AppException>(ex => new ErrorResponse(ex.Type.ToStatusCode(), ApiResponse.Fail(ex.Errors)));
        Map<BadHttpRequestException>(ex => ErrorResponse.Create(ex.StatusCode, ex.Message));
        Map<System.ComponentModel.DataAnnotations.ValidationException>(ex => new ErrorResponse(
            StatusCodes.Status400BadRequest,
            ApiResponse.Fail(ValidationErrorMessage, ex.ValidationResult.MemberNames.DefaultIfEmpty()
                .Select(member => new ApiError(ErrorType.Validation.ToString(), ex.ValidationResult.ErrorMessage ?? ex.Message, member)))));
    }

    /// <summary>
    /// Inclui mensagem e stack trace das exceções não tratadas na resposta.
    /// <c>null</c> (padrão) = apenas no ambiente Development. Nunca habilite em produção.
    /// </summary>
    public bool? IncludeExceptionDetails { get; set; }

    /// <summary>Mensagem retornada para exceções não mapeadas (HTTP 500).</summary>
    public string UnexpectedErrorMessage { get; set; } = "Ocorreu um erro inesperado. Tente novamente mais tarde.";

    /// <summary>Mensagem geral das respostas de validação (ModelState, Minimal APIs, DataAnnotations).</summary>
    public string ValidationErrorMessage { get; set; } = ApiResponse.ValidationFailedMessage;

    /// <summary>
    /// Converte para <see cref="ApiResponse"/> todo ProblemDetails escrito pelo ASP.NET Core
    /// (status code pages, validação de Minimal APIs, <c>Results.Problem</c>). Padrão: <c>true</c>.
    /// </summary>
    public bool ConvertProblemDetails { get; set; } = true;

    /// <summary>Nível de log das exceções que resultam em 4xx. Padrão: <see cref="LogLevel.Information"/>. 5xx são sempre <see cref="LogLevel.Error"/>.</summary>
    public LogLevel ClientErrorLogLevel { get; set; } = LogLevel.Information;

    /// <summary>
    /// Mapeia uma exceção (e suas derivadas) para um status HTTP, usando <see cref="Exception.Message"/> como mensagem.
    /// Ex.: <c>options.Map&lt;DbUpdateConcurrencyException&gt;(409, "Concurrency")</c>.
    /// </summary>
    /// <remarks>A mensagem da exceção vai para o cliente: mapeie apenas exceções com mensagens seguras.</remarks>
    public ApiErrorHandlingOptions Map<TException>(int statusCode, string? code = null)
        where TException : Exception =>
        Map<TException>(ex => ErrorResponse.Create(statusCode, ex.Message, code));

    /// <summary>
    /// Mapeia uma exceção (e suas derivadas) para um <see cref="Error"/>; o status vem de <see cref="Error.Type"/>.
    /// Ex.: <c>options.Map&lt;KeyNotFoundException&gt;(ex =&gt; Error.NotFound(ex.Message))</c>.
    /// </summary>
    public ApiErrorHandlingOptions Map<TException>(Func<TException, Error> toError)
        where TException : Exception
    {
        ArgumentNullException.ThrowIfNull(toError);
        return Map<TException>(ex =>
        {
            var error = toError(ex);
            return new ErrorResponse(error.Type.ToStatusCode(), ApiResponse.Fail(error));
        });
    }

    /// <summary>Mapeia uma exceção (e suas derivadas) para um status e uma resposta montados por você.</summary>
    public ApiErrorHandlingOptions Map<TException>(Func<TException, ErrorResponse> toResponse)
        where TException : Exception
    {
        ArgumentNullException.ThrowIfNull(toResponse);
        _mappings[typeof(TException)] = ex => toResponse((TException)ex);
        return this;
    }

    /// <summary>Procura o mapeamento do tipo mais específico (a própria classe da exceção e depois as classes base).</summary>
    internal ErrorResponse? Resolve(Exception exception)
    {
        for (var type = exception.GetType(); type is not null; type = type.BaseType)
        {
            if (_mappings.TryGetValue(type, out var map))
            {
                return map(exception);
            }
        }

        return null;
    }
}
