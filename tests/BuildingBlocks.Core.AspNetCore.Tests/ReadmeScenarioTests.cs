using System.ComponentModel.DataAnnotations;
using BuildingBlocks.Core.Extensions;
using BuildingBlocks.Core.Pagination;
using BuildingBlocks.Core.Responses;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace BuildingBlocks.Core.AspNetCore.Tests;

public sealed class ReadmeScenarioTests
{
    [Fact]
    public async Task PageRequest_via_AsParameters_e_resposta_paginada()
    {
        await using var app = await TestApp.StartAsync(a => a.MapGet("/numbers", ([AsParameters] PageRequest page) =>
            Microsoft.AspNetCore.Http.Results.Ok(ApiResponse.Paged(Enumerable.Range(1, 45).AsQueryable().ToPagedResult(page)))));

        var (status, body) = await app.GetAsync("/numbers?page=3&pageSize=20");
        var (_, defaults) = await app.GetAsync("/numbers");

        Assert.Equal(200, status);
        Assert.Equal([41, 42, 43, 44, 45], body.GetProperty("data").EnumerateArray().Select(e => e.GetInt32()));
        Assert.Equal((3, false), (body.GetProperty("pagination").GetProperty("totalPages").GetInt32(),
            body.GetProperty("pagination").GetProperty("hasNextPage").GetBoolean()));
        Assert.Equal(PageRequest.DefaultPageSize, defaults.GetProperty("pagination").GetProperty("pageSize").GetInt32());
    }

    [Theory]
    [InlineData("", 1, 20)]
    [InlineData("?page=0&pageSize=500", 1, 100)]
    [InlineData("?pageSize=5", 1, 5)]
    public async Task PageRequest_em_controller_e_opcional_e_normalizado(string query, int page, int pageSize)
    {
        await using var app = await TestApp.StartAsync();

        var response = await app.Client.GetAsync(new Uri("/mvc/page" + query, UriKind.Relative), TestContext.Current.CancellationToken);
        var (status, body) = await TestApp.ReadAsync(response);

        Assert.Equal((200, page, pageSize), (status, body.GetProperty("page").GetInt32(), body.GetProperty("pageSize").GetInt32()));
    }

    [Fact]
    public async Task Validacao_automatica_de_Minimal_APIs_vira_ApiResponse()
    {
        await using var app = await TestApp.StartAsync(
            a => a.MapPost("/customers", (CreateCustomer customer) => Microsoft.AspNetCore.Http.Results.Ok()),
            servicesBefore: s => s.AddValidation());

        var (status, body) = await app.PostJsonAsync("/customers", """{"email": "x"}""");

        Assert.Equal(400, status);
        body.AssertFailure("Um ou mais erros de validação ocorreram.");
        Assert.Contains(body.ErrorsOf(), e => e.Str("field") == "Name" && e.Str("code") == "Validation");
    }

    [Fact]
    public async Task Corpo_json_invalido_em_minimal_api_vira_400_padrao()
    {
        await using var app = await TestApp.StartAsync(a =>
            a.MapPost("/customers", (CreateCustomer customer) => Microsoft.AspNetCore.Http.Results.Ok()));

        var (status, body) = await app.PostJsonAsync("/customers", "{ invalido");

        Assert.Equal(400, status);
        Assert.False(body.GetProperty("success").GetBoolean());
        Assert.Equal("BadRequest", body.ErrorsOf()[0].Str("code"));
    }
}

public sealed class CreateCustomer
{
    [Required(ErrorMessage = "O nome é obrigatório.")]
    public string? Name { get; set; }

    [EmailAddress]
    public string? Email { get; set; }
}
