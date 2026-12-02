using System.ComponentModel.DataAnnotations;
using BuildingBlocks.Core.Pagination;
using BuildingBlocks.Core.Responses;
using BuildingBlocks.Core.Results;
using Microsoft.AspNetCore.Mvc;

namespace BuildingBlocks.Core.AspNetCore.Tests;

public sealed class CreateProductRequest
{
    [Required(ErrorMessage = "O nome é obrigatório.")]
    public string? Name { get; set; }

    [Range(1, 100, ErrorMessage = "A quantidade deve estar entre 1 e 100.")]
    public int Quantity { get; set; }
}

[ApiController]
[Route("mvc")]
public sealed class TestController : ControllerBase
{
    [HttpPost("products")]
    public IActionResult Create(CreateProductRequest request) => Ok(ApiResponse.Ok(request));

    [HttpGet("missing")]
    public IActionResult Missing() => NotFound();

    [HttpGet("result/{id:int}")]
    public IActionResult Get(int id)
    {
        Result<string> result = id == 1 ? "um" : Error.NotFound("Item não encontrado.", "Item.NotFound");
        return result.ToActionResult();
    }

    [HttpGet("page")]
    public IActionResult Page([FromQuery] PageRequest paging) => Ok(paging);

    [HttpGet("throw")]
    public IActionResult Throw() => throw new Core.Exceptions.ForbiddenException();
}
