using BuildingBlocks.Core.Responses;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace BuildingBlocks.Core.AspNetCore.ErrorHandling;

/// <summary>Converte exceções não tratadas em <see cref="ApiResponse"/> com o status adequado.</summary>
internal sealed partial class ApiExceptionHandler(
    IOptions<ApiErrorHandlingOptions> options,
    IHostEnvironment environment,
    ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    /// <summary>Status não oficial (nginx) para requisições abortadas pelo cliente.</summary>
    internal const int ClientClosedRequest = 499;

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var request = httpContext.Request;

        if (exception is OperationCanceledException && httpContext.RequestAborted.IsCancellationRequested)
        {
            LogRequestAborted(logger, request.Method, request.Path);
            httpContext.Response.StatusCode = ClientClosedRequest;
            return true;
        }

        var settings = options.Value;
        var mapped = settings.Resolve(exception);
        var error = mapped ?? Unexpected(exception, settings);

        if (error.StatusCode >= StatusCodes.Status500InternalServerError)
        {
            LogServerError(logger, exception, request.Method, request.Path, error.StatusCode);
        }
        else
        {
            LogClientError(logger, settings.ClientErrorLogLevel, request.Method, request.Path, error.StatusCode,
                error.Body.Errors is [var first, ..] ? first.Code : null, error.Body.Message);
        }

        await ApiResponseWriter.WriteAsync(httpContext, error.StatusCode, error.Body, cancellationToken).ConfigureAwait(false);
        return true;
    }

    private ErrorResponse Unexpected(Exception exception, ApiErrorHandlingOptions settings)
    {
        if (!(settings.IncludeExceptionDetails ?? environment.IsDevelopment()))
        {
            return ErrorResponse.Create(StatusCodes.Status500InternalServerError, settings.UnexpectedErrorMessage);
        }

        var error = new ApiError(StatusCodeInfo.Code(StatusCodes.Status500InternalServerError), exception.Message)
        {
            Detail = exception.ToString(),
        };
        return new ErrorResponse(StatusCodes.Status500InternalServerError, ApiResponse.Fail(exception.Message, [error]));
    }

    [LoggerMessage(EventId = 5001, Level = LogLevel.Error, Message = "Erro não tratado em {Method} {Path}; respondendo {StatusCode}")]
    private static partial void LogServerError(ILogger logger, Exception exception, string method, PathString path, int statusCode);

    [LoggerMessage(EventId = 5002, Message = "{Method} {Path} respondeu {StatusCode} ({ErrorCode}): {ErrorMessage}")]
    private static partial void LogClientError(ILogger logger, LogLevel level, string method, PathString path, int statusCode, string? errorCode, string? errorMessage);

    [LoggerMessage(EventId = 5003, Level = LogLevel.Debug, Message = "{Method} {Path} cancelada pelo cliente")]
    private static partial void LogRequestAborted(ILogger logger, string method, PathString path);
}
