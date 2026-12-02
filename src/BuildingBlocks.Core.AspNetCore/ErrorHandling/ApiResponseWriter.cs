using System.Text.Json;
using BuildingBlocks.Core.Responses;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace BuildingBlocks.Core.AspNetCore.ErrorHandling;

internal static class ApiResponseWriter
{
    private static readonly JsonSerializerOptions FallbackOptions = new(JsonSerializerDefaults.Web);

    /// <summary>Preenche o trace id com o identificador da requisição, quando não houver Activity.</summary>
    public static T WithTraceId<T>(this T response, HttpContext context)
        where T : ApiResponse
    {
        response.TraceId ??= context.TraceIdentifier;
        return response;
    }

    public static Task WriteAsync(HttpContext context, int statusCode, ApiResponse response, CancellationToken cancellationToken)
    {
        var jsonOptions = context.RequestServices.GetService<IOptions<JsonOptions>>()?.Value.SerializerOptions ?? FallbackOptions;
        context.Response.StatusCode = statusCode;
        return context.Response.WriteAsJsonAsync(
            response.WithTraceId(context),
            response.GetType(),
            jsonOptions,
            contentType: "application/json; charset=utf-8",
            cancellationToken);
    }
}
