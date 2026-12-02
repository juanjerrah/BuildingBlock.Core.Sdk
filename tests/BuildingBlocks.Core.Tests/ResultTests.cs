using BuildingBlocks.Core.Exceptions;
using BuildingBlocks.Core.Results;

namespace BuildingBlocks.Core.Tests;

public sealed class ResultTests
{
    private static Result<int> Parse(string value) =>
        int.TryParse(value, out var number) ? number : Error.Validation("Não é um número.", "value");

    [Fact]
    public void Conversoes_implicitas_criam_sucesso_e_falha()
    {
        var success = Parse("42");
        var failure = Parse("x");

        Assert.True(success.IsSuccess);
        Assert.Equal(42, success.Value);
        Assert.True(failure.IsFailure);
        Assert.Equal(("Validation", "value", ErrorType.Validation), (failure.Error.Code, failure.Error.Field, failure.Error.Type));
    }

    [Fact]
    public void Acessar_valor_de_falha_lanca_excecao()
    {
        var failure = Parse("x");

        Assert.Throws<InvalidOperationException>(() => failure.Value);
        Assert.Equal(-1, failure.GetValueOrDefault(-1));
    }

    [Fact]
    public void Map_Bind_e_Ensure_encadeiam_e_propagam_erros()
    {
        var doubled = Parse("21").Map(n => n * 2);
        var positive = Parse("-5").Ensure(n => n > 0, Error.BusinessRule("Deve ser positivo.", "Number.Negative"));
        var chained = Parse("x").Bind(n => Result.Success(n.ToString(System.Globalization.CultureInfo.InvariantCulture)));

        Assert.Equal(42, doubled.Value);
        Assert.Equal("Number.Negative", positive.Error!.Code);
        Assert.Equal("Validation", chained.Error!.Code);
    }

    [Fact]
    public void Combine_agrega_todos_os_erros()
    {
        var combined = Result.Combine(
            Result.Success(),
            Error.Validation("Nome obrigatório.", "Name"),
            Error.Validation("E-mail inválido.", "Email"));

        Assert.Equal(["Name", "Email"], combined.Errors.Select(e => e.Field));
    }

    [Fact]
    public void GetValueOrThrow_lanca_AppException_com_os_erros()
    {
        Result<int> failure = Error.NotFound("Pedido não encontrado.", "Order.NotFound");

        var ex = Assert.Throws<AppException>(() => failure.GetValueOrThrow());

        Assert.Equal((ErrorType.NotFound, "Order.NotFound", "Pedido não encontrado."), (ex.Type, ex.Code, ex.Message));
    }

    [Fact]
    public void Excecoes_especializadas_carregam_tipo_e_codigo()
    {
        var notFound = NotFoundException.For<ResultTests>(7);
        var validation = new ValidationException(new Dictionary<string, string[]>
        {
            ["Name"] = ["Obrigatório."],
            ["Email"] = ["Obrigatório.", "Inválido."],
        });

        Assert.Equal((ErrorType.NotFound, "ResultTests.NotFound", "ResultTests '7' não encontrado(a)."), (notFound.Type, notFound.Code, notFound.Message));
        Assert.Equal(3, validation.Errors.Count);
        Assert.Equal("Um ou mais erros de validação ocorreram.", validation.Message);
    }

    [Fact]
    public void Failure_sem_erros_nao_e_permitido()
    {
        Assert.Throws<ArgumentException>(() => Result.Failure([]));
    }
}
