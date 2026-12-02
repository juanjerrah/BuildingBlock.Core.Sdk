using System.Diagnostics;
using System.Text.Json;
using BuildingBlocks.Core.Extensions;
using BuildingBlocks.Core.Responses;
using BuildingBlocks.Core.Results;

namespace BuildingBlocks.Core.Tests;

public sealed class ApiResponseTests
{
    private static readonly JsonSerializerOptions PascalCaseOptions = new();

    private sealed record Product(int Id, string Name);

    [Fact]
    public void Sucesso_serializa_no_formato_padrao_independente_das_opcoes_do_serializer()
    {
        var json = JsonSerializer.Serialize(ApiResponse.Ok(new Product(1, "Cafe")), PascalCaseOptions);

        Assert.Equal("""{"success":true,"data":{"Id":1,"Name":"Cafe"},"errors":[]}""", json);
    }

    [Fact]
    public void Erro_serializa_mensagem_erros_e_omite_campos_nulos()
    {
        var response = ApiResponse.Fail([
            Error.Validation("Nome obrigatório.", "name"),
            Error.Validation("E-mail inválido.", "email"),
        ]);

        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(response));
        var root = doc.RootElement;

        Assert.False(root.GetProperty("success").GetBoolean());
        Assert.Equal(ApiResponse.ValidationFailedMessage, root.GetProperty("message").GetString());
        Assert.Equal(2, root.GetProperty("errors").GetArrayLength());
        Assert.Equal("name", root.GetProperty("errors")[0].GetProperty("field").GetString());
        Assert.False(root.GetProperty("errors")[0].TryGetProperty("detail", out _));
        Assert.False(root.TryGetProperty("data", out _));
    }

    [Fact]
    public void Resposta_e_desserializavel_por_clientes()
    {
        var json = ApiResponse.Ok(new Product(1, "Café"), "ok").ToJson();

        var response = json.FromJson<ApiResponse<Product>>();

        Assert.Equal((true, "ok", new Product(1, "Café")), (response!.Success, response.Message, response.Data));
    }

    [Fact]
    public void Paginada_inclui_dados_de_paginacao()
    {
        var page = Enumerable.Range(1, 45).ToPagedResult(page: 2, pageSize: 20);

        var response = ApiResponse.Paged(page);

        Assert.Equal(Enumerable.Range(21, 20), response.Data);
        Assert.Equal((2, 20, 45, 3, true, true),
            (response.Pagination.Page, response.Pagination.PageSize, response.Pagination.TotalCount,
             response.Pagination.TotalPages, response.Pagination.HasPreviousPage, response.Pagination.HasNextPage));
    }

    [Fact]
    public void FromResult_converte_sucesso_e_falha()
    {
        Result<int> success = 10;
        Result<int> failure = Error.Conflict("Já existe.", "Product.Duplicated");

        var ok = Assert.IsType<ApiResponse<int>>(ApiResponse.FromResult(success));
        var fail = ApiResponse.FromResult(failure);

        Assert.Equal(10, ok.Data);
        Assert.Equal(("Já existe.", "Product.Duplicated"), (fail.Message, fail.Errors.Single().Code));
    }

    [Fact]
    public void TraceId_vem_da_Activity_corrente()
    {
        using var activity = new Activity("test").SetIdFormat(ActivityIdFormat.W3C).Start();

        var response = ApiResponse.Ok();

        Assert.Equal(activity.TraceId.ToHexString(), response.TraceId);
    }
}
