using BuildingBlocks.Core.Responses;
using BuildingBlocks.Core.Results;
using Microsoft.AspNetCore.Mvc;

namespace BuildingBlocks.Core.AspNetCore.ErrorHandling;

/// <summary>MVC: resposta de ModelState inválido (controllers com <c>[ApiController]</c>) no formato <see cref="ApiResponse"/>.</summary>
internal static class InvalidModelStateResponse
{
    private const string InvalidValueMessage = "Valor inválido.";

    public static IActionResult Create(ActionContext context, string message)
    {
        var errors = context.ModelState
            .Where(entry => entry.Value is { Errors.Count: > 0 })
            .SelectMany(entry => entry.Value!.Errors.Select(error => new ApiError(
                ErrorType.Validation.ToString(),
                string.IsNullOrWhiteSpace(error.ErrorMessage) ? InvalidValueMessage : error.ErrorMessage,
                string.IsNullOrEmpty(entry.Key) ? null : entry.Key)));

        var response = ApiResponse.Fail(message, errors).WithTraceId(context.HttpContext);
        return new BadRequestObjectResult(response) { ContentTypes = { "application/json" } };
    }
}
