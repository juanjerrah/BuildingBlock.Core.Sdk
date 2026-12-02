using BuildingBlocks.Core.Exceptions;
using BuildingBlocks.Core.Results;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace BuildingBlocks.Core.AspNetCore.Tests;

public sealed class ErrorHandlingTests
{
    [Fact]
    public async Task AppException_vira_status_do_tipo_com_codigo_e_mensagem()
    {
        await using var app = await TestApp.StartAsync(a =>
            a.MapGet("/orders/{id}", (Guid id) => { throw NotFoundException.For<Order>(id); }));
        var id = Guid.NewGuid();

        var (status, body) = await app.GetAsync($"/orders/{id}");

        Assert.Equal(404, status);
        body.AssertFailure($"Order '{id}' não encontrado(a).");
        Assert.Equal("Order.NotFound", Assert.Single(body.ErrorsOf()).Str("code"));
    }

    [Theory]
    [InlineData("conflict", 409)]
    [InlineData("rule", 422)]
    [InlineData("unauthorized", 401)]
    public async Task Especializacoes_de_AppException_tem_status_proprio(string kind, int expected)
    {
        await using var app = await TestApp.StartAsync(a => a.MapGet("/{kind}", string (string kind) => kind switch
        {
            "conflict" => throw new ConflictException("Já existe."),
            "rule" => throw new BusinessRuleException("Saldo insuficiente.", "Account.InsufficientFunds"),
            _ => throw new UnauthorizedException(),
        }));

        var (status, _) = await app.GetAsync($"/{kind}");

        Assert.Equal(expected, status);
    }

    [Fact]
    public async Task ValidationException_lista_erros_por_campo()
    {
        await using var app = await TestApp.StartAsync(a => a.MapPost("/customers", () =>
        {
            throw new ValidationException([
                Error.Validation("Nome obrigatório.", "name"),
                Error.Validation("E-mail inválido.", "email", "Customer.InvalidEmail"),
            ]);
        }));

        var (status, body) = await app.PostJsonAsync("/customers", "{}");

        Assert.Equal(400, status);
        body.AssertFailure("Um ou mais erros de validação ocorreram.");
        Assert.Equal(
            [("Validation", "name"), ("Customer.InvalidEmail", "email")],
            body.ErrorsOf().Select(e => (e.Str("code"), e.Str("field"))));
    }

    [Fact]
    public async Task Excecao_nao_mapeada_em_producao_esconde_detalhes()
    {
        await using var app = await TestApp.StartAsync(a =>
            a.MapGet("/boom", () => { throw new InvalidOperationException("connection string secreta"); }));

        var (status, body) = await app.GetAsync("/boom");

        Assert.Equal(500, status);
        body.AssertFailure("Ocorreu um erro inesperado. Tente novamente mais tarde.");
        var error = Assert.Single(body.ErrorsOf());
        Assert.Equal("Unexpected", error.Str("code"));
        Assert.Null(error.Str("detail"));
        Assert.DoesNotContain("secreta", body.GetRawText(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Excecao_nao_mapeada_em_desenvolvimento_inclui_detalhes()
    {
        await using var app = await TestApp.StartAsync(
            a => a.MapGet("/boom", () => { throw new InvalidOperationException("falhou"); }),
            environment: "Development");

        var (status, body) = await app.GetAsync("/boom");

        Assert.Equal(500, status);
        body.AssertFailure("falhou");
        Assert.Contains("InvalidOperationException", Assert.Single(body.ErrorsOf()).Str("detail"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Mapeamentos_customizados_por_status_e_por_Error_incluindo_derivadas()
    {
        await using var app = await TestApp.StartAsync(
            a =>
            {
                a.MapGet("/timeout", () => { throw new TimeoutException("O provedor não respondeu."); });
                a.MapGet("/key", () => { throw new KeyNotFoundException("Chave x."); });
                a.MapGet("/derived", () => { throw new ArgumentNullException("id", "Id é obrigatório."); });
            },
            configure: o => o
                .Map<TimeoutException>(StatusCodes.Status504GatewayTimeout, "Upstream.Timeout")
                .Map<KeyNotFoundException>(ex => Error.NotFound(ex.Message, "Key.NotFound"))
                .Map<ArgumentException>(StatusCodes.Status400BadRequest));

        var (timeoutStatus, timeoutBody) = await app.GetAsync("/timeout");
        var (keyStatus, keyBody) = await app.GetAsync("/key");
        var (derivedStatus, derivedBody) = await app.GetAsync("/derived");

        Assert.Equal((504, "Upstream.Timeout"), (timeoutStatus, timeoutBody.ErrorsOf()[0].Str("code")));
        Assert.Equal((404, "Key.NotFound"), (keyStatus, keyBody.ErrorsOf()[0].Str("code")));
        Assert.Equal((400, "BadRequest"), (derivedStatus, derivedBody.ErrorsOf()[0].Str("code")));
    }

    [Fact]
    public async Task Rota_inexistente_recebe_corpo_padrao()
    {
        await using var app = await TestApp.StartAsync();

        var (status, body) = await app.GetAsync("/nao-existe");

        Assert.Equal(404, status);
        body.AssertFailure("Recurso não encontrado.");
        Assert.Equal("NotFound", body.ErrorsOf()[0].Str("code"));
    }

    [Fact]
    public async Task ProblemDetails_de_validacao_e_customizado_viram_ApiResponse()
    {
        await using var app = await TestApp.StartAsync(a =>
        {
            a.MapGet("/validation", () => Microsoft.AspNetCore.Http.Results.ValidationProblem(
                new Dictionary<string, string[]> { ["Email"] = ["E-mail inválido."] }));
            a.MapGet("/problem", () => Microsoft.AspNetCore.Http.Results.Problem(title: "Estoque bloqueado.", statusCode: 409));
        });

        var (validationStatus, validationBody) = await app.GetAsync("/validation");
        var (problemStatus, problemBody) = await app.GetAsync("/problem");

        Assert.Equal(400, validationStatus);
        validationBody.AssertFailure("Um ou mais erros de validação ocorreram.");
        Assert.Equal(("Validation", "Email", "E-mail inválido."),
            (validationBody.ErrorsOf()[0].Str("code"), validationBody.ErrorsOf()[0].Str("field"), validationBody.ErrorsOf()[0].Str("message")));
        Assert.Equal(409, problemStatus);
        problemBody.AssertFailure("Estoque bloqueado.");
        Assert.Equal("Conflict", problemBody.ErrorsOf()[0].Str("code"));
    }

    [Fact]
    public async Task Funciona_mesmo_com_AddProblemDetails_registrado_antes()
    {
        await using var app = await TestApp.StartAsync(servicesBefore: s => s.AddProblemDetails());

        var (status, body) = await app.GetAsync("/nao-existe");

        Assert.Equal(404, status);
        body.AssertFailure("Recurso não encontrado.");
    }

    [Fact]
    public async Task ConvertProblemDetails_desligado_mantem_ProblemDetails()
    {
        await using var app = await TestApp.StartAsync(configure: o => o.ConvertProblemDetails = false);

        using var response = await app.Client.GetAsync(new Uri("/nao-existe", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    private sealed record Order;
}
