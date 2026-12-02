using BuildingBlocks.Core.Results;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace BuildingBlocks.Core.AspNetCore.Tests;

public sealed class ResultAndMvcTests
{
    private sealed record Product(int Id, string Name);

    private static Result<Product> Find(int id) =>
        id == 1 ? new Product(1, "Teclado") : Error.NotFound("Produto não encontrado.", "Product.NotFound");

    [Fact]
    public async Task ToApiResult_sucesso_retorna_envelope_com_dados()
    {
        await using var app = await TestApp.StartAsync(a => a.MapGet("/products/{id:int}", (int id) => Find(id).ToApiResult()));

        var (status, body) = await app.GetAsync("/products/1");

        Assert.Equal(200, status);
        Assert.True(body.GetProperty("success").GetBoolean());
        Assert.Equal("Teclado", body.GetProperty("data").GetProperty("name").GetString());
        Assert.Empty(body.ErrorsOf());
    }

    [Fact]
    public async Task ToApiResult_falha_usa_status_do_tipo_do_erro()
    {
        await using var app = await TestApp.StartAsync(a => a.MapGet("/products/{id:int}", (int id) => Find(id).ToApiResult()));

        var (status, body) = await app.GetAsync("/products/2");

        Assert.Equal(404, status);
        Assert.False(body.GetProperty("success").GetBoolean());
        Assert.Equal(("Product.NotFound", "Produto não encontrado."), (body.ErrorsOf()[0].Str("code"), body.Str("message")));
    }

    [Fact]
    public async Task ToCreatedApiResult_e_NoContent()
    {
        await using var app = await TestApp.StartAsync(a =>
        {
            a.MapPost("/products", () => Find(1).ToCreatedApiResult(p => $"/products/{p.Id}"));
            a.MapDelete("/products/{id:int}", (int id) => Find(id).Bind(_ => Result.Success()).ToApiResult(StatusCodes.Status204NoContent));
        });

        using var created = await app.Client.PostAsync(new Uri("/products", UriKind.Relative), null, TestContext.Current.CancellationToken);
        using var deleted = await app.Client.DeleteAsync(new Uri("/products/1", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(201, (int)created.StatusCode);
        Assert.Equal("/products/1", created.Headers.Location?.OriginalString);
        Assert.Equal(204, (int)deleted.StatusCode);
    }

    [Fact]
    public async Task Mvc_ModelState_invalido_vira_ApiResponse_com_campos()
    {
        await using var app = await TestApp.StartAsync();

        var (status, body) = await app.PostJsonAsync("/mvc/products", """{"quantity": 500}""");

        Assert.Equal(400, status);
        body.AssertFailure("Um ou mais erros de validação ocorreram.");
        Assert.Equal(
            ["Name: O nome é obrigatório.", "Quantity: A quantidade deve estar entre 1 e 100."],
            body.ErrorsOf().Select(e => $"{e.Str("field")}: {e.Str("message")}").Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task Mvc_erro_sem_corpo_e_Result_e_excecao()
    {
        await using var app = await TestApp.StartAsync();

        var (missingStatus, missingBody) = await app.GetAsync("/mvc/missing");
        var (okStatus, okBody) = await app.GetAsync("/mvc/result/1");
        var (failStatus, failBody) = await app.GetAsync("/mvc/result/2");
        var (forbiddenStatus, forbiddenBody) = await app.GetAsync("/mvc/throw");

        Assert.Equal(404, missingStatus);
        missingBody.AssertFailure("Recurso não encontrado.");
        Assert.Equal((200, "um"), (okStatus, okBody.Str("data")));
        Assert.Equal((404, "Item.NotFound"), (failStatus, failBody.ErrorsOf()[0].Str("code")));
        Assert.Equal(403, forbiddenStatus);
        forbiddenBody.AssertFailure("Acesso negado.");
    }
}
