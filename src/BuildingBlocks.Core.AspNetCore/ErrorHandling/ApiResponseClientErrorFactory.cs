using BuildingBlocks.Core.Responses;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;

namespace BuildingBlocks.Core.AspNetCore.ErrorHandling;

/// <summary>
/// MVC: converte respostas de erro sem corpo de controllers com <c>[ApiController]</c> (ex.: <c>return NotFound();</c>)
/// em <see cref="ApiResponse"/>, no lugar do ProblemDetails padrão.
/// </summary>
internal sealed class ApiResponseClientErrorFactory : IClientErrorFactory
{
    public IActionResult GetClientError(ActionContext actionContext, IClientErrorActionResult clientError)
    {
        var statusCode = clientError.StatusCode ?? StatusCodes.Status500InternalServerError;
        var response = ErrorResponse.Create(statusCode, StatusCodeInfo.Message(statusCode)).Body.WithTraceId(actionContext.HttpContext);
        return new ObjectResult(response) { StatusCode = statusCode, ContentTypes = { "application/json" } };
    }
}
