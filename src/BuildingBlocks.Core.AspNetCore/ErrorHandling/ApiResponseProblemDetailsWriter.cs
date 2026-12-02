using BuildingBlocks.Core.Responses;
using BuildingBlocks.Core.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;

namespace BuildingBlocks.Core.AspNetCore.ErrorHandling;

/// <summary>
/// Escreve como <see cref="ApiResponse"/> todo ProblemDetails produzido pelo ASP.NET Core
/// (status code pages, validação de Minimal APIs, <c>Results.Problem</c>, fallback do exception handler).
/// </summary>
internal sealed class ApiResponseProblemDetailsWriter(IOptions<ApiErrorHandlingOptions> options) : IProblemDetailsWriter
{
    // Títulos genéricos que o ASP.NET Core preenche sozinho: trocados pela mensagem padrão em pt-BR.
    private static readonly HashSet<string> DefaultTitles = new(StringComparer.Ordinal)
    {
        "An error occurred while processing your request.",
        "One or more validation errors occurred.",
    };

    public bool CanWrite(ProblemDetailsContext context) => options.Value.ConvertProblemDetails;

    public ValueTask WriteAsync(ProblemDetailsContext context)
    {
        var httpContext = context.HttpContext;
        var problem = context.ProblemDetails;
        var statusCode = problem.Status ?? httpContext.Response.StatusCode;

        var response = problem is HttpValidationProblemDetails { Errors.Count: > 0 } validation
            ? ApiResponse.Fail(
                Message(problem, statusCode, options.Value.ValidationErrorMessage),
                validation.Errors.SelectMany(kv => kv.Value.Select(message =>
                    new ApiError(ErrorType.Validation.ToString(), message, string.IsNullOrEmpty(kv.Key) ? null : kv.Key))))
            : ErrorResponse.Create(statusCode, Message(problem, statusCode, defaultMessage: null)).Body;

        return new ValueTask(ApiResponseWriter.WriteAsync(httpContext, statusCode, response, httpContext.RequestAborted));
    }

    private static string Message(ProblemDetails problem, int statusCode, string? defaultMessage)
    {
        if (!string.IsNullOrWhiteSpace(problem.Detail))
        {
            return problem.Detail;
        }

        var isDefaultTitle = string.IsNullOrWhiteSpace(problem.Title)
            || DefaultTitles.Contains(problem.Title)
            || problem.Title == ReasonPhrases.GetReasonPhrase(statusCode);

        return isDefaultTitle ? defaultMessage ?? StatusCodeInfo.Message(statusCode) : problem.Title!;
    }
}
