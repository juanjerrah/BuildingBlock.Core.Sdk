using BuildingBlocks.Core.Responses;
using BuildingBlocks.Core.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace BuildingBlocks.Core.AspNetCore;

/// <summary>
/// Converte <see cref="Result"/> em respostas HTTP no formato <see cref="ApiResponse"/>:
/// <see cref="IResult"/> para Minimal APIs e <see cref="IActionResult"/> para controllers.
/// Em falha, o status vem do <see cref="ErrorType"/> do primeiro erro.
/// </summary>
public static class ResultHttpExtensions
{
    /// <summary>Minimal APIs: sucesso → <paramref name="successStatusCode"/> (204 sem corpo); falha → status do erro.</summary>
    public static IResult ToApiResult(this Result result, int successStatusCode = StatusCodes.Status200OK)
    {
        ArgumentNullException.ThrowIfNull(result);
        if (result.IsFailure)
        {
            return Failure(result);
        }

        return successStatusCode == StatusCodes.Status204NoContent
            ? Microsoft.AspNetCore.Http.Results.NoContent()
            : Microsoft.AspNetCore.Http.Results.Json(ApiResponse.Ok(), statusCode: successStatusCode);
    }

    /// <summary>Minimal APIs: sucesso → <see cref="ApiResponse{T}"/> com <paramref name="successStatusCode"/>; falha → status do erro.</summary>
    public static IResult ToApiResult<T>(this Result<T> result, int successStatusCode = StatusCodes.Status200OK)
    {
        ArgumentNullException.ThrowIfNull(result);
        return result.IsFailure
            ? Failure(result)
            : Microsoft.AspNetCore.Http.Results.Json(ApiResponse.Ok(result.Value), statusCode: successStatusCode);
    }

    /// <summary>Minimal APIs: sucesso → 201 Created com header <c>Location</c>; falha → status do erro.</summary>
    public static IResult ToCreatedApiResult<T>(this Result<T> result, Func<T, string> location)
    {
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(location);
        return result.IsFailure
            ? Failure(result)
            : Microsoft.AspNetCore.Http.Results.Created(location(result.Value), ApiResponse.Ok(result.Value));
    }

    /// <summary>Controllers: sucesso → <paramref name="successStatusCode"/> (204 sem corpo); falha → status do erro.</summary>
    public static IActionResult ToActionResult(this Result result, int successStatusCode = StatusCodes.Status200OK)
    {
        ArgumentNullException.ThrowIfNull(result);
        if (result.IsFailure)
        {
            return FailureAction(result);
        }

        return successStatusCode == StatusCodes.Status204NoContent
            ? new NoContentResult()
            : new ObjectResult(ApiResponse.Ok()) { StatusCode = successStatusCode };
    }

    /// <summary>Controllers: sucesso → <see cref="ApiResponse{T}"/> com <paramref name="successStatusCode"/>; falha → status do erro.</summary>
    public static IActionResult ToActionResult<T>(this Result<T> result, int successStatusCode = StatusCodes.Status200OK)
    {
        ArgumentNullException.ThrowIfNull(result);
        return result.IsFailure
            ? FailureAction(result)
            : new ObjectResult(ApiResponse.Ok(result.Value)) { StatusCode = successStatusCode };
    }

    /// <summary>Controllers: sucesso → 201 Created com header <c>Location</c>; falha → status do erro.</summary>
    public static IActionResult ToCreatedActionResult<T>(this Result<T> result, Func<T, string> location)
    {
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(location);
        return result.IsFailure
            ? FailureAction(result)
            : new CreatedResult(location(result.Value), ApiResponse.Ok(result.Value));
    }

    private static IResult Failure(Result result) =>
        Microsoft.AspNetCore.Http.Results.Json(ApiResponse.Fail(result.Errors), statusCode: result.Error!.Type.ToStatusCode());

    private static ObjectResult FailureAction(Result result) =>
        new(ApiResponse.Fail(result.Errors)) { StatusCode = result.Error!.Type.ToStatusCode() };
}
