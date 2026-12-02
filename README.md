# BuildingBlocks.Core

Utilidades que servem para qualquer aplicação .NET: **modelo padronizado de resposta de API**, **tratamento global de erros**, **Result pattern**, **exceções tipadas**, **paginação** e **extensions** para string, números, datas, coleções, enums e documentos brasileiros (CPF/CNPJ).

## Sumário

1. [Pacotes](#pacotes)
2. [Início rápido](#início-rápido)
3. [ApiResponse: o formato padrão](#apiresponse-o-formato-padrão)
4. [Result pattern](#result-pattern)
5. [Exceções](#exceções)
6. [Tratamento global de erros](#tratamento-global-de-erros)
   - [O que é convertido](#o-que-é-convertido) · [Opções](#opções) · [Mapeando exceções](#mapeando-exceções) · [Logs](#logs)
7. [Result em endpoints](#result-em-endpoints)
8. [Paginação](#paginação)
9. [Extensions](#extensions)
   - [String](#string) · [CPF e CNPJ](#cpf-e-cnpj) · [Números](#números) · [Datas](#datas) · [Coleções e IQueryable](#coleções-e-iqueryable) · [Enum, Guid e JSON](#enum-guid-e-json)
10. [Consumindo a API com BuildingBlocks.Http](#consumindo-a-api-com-buildingblockshttp)

---

## Pacotes

| Pacote | Quando instalar |
|---|---|
| `BuildingBlocks.Core` | Qualquer projeto: APIs, workers, bibliotecas de domínio. Não depende de ASP.NET Core. |
| `BuildingBlocks.Core.AspNetCore` | APIs ASP.NET Core (Minimal APIs e/ou controllers). Traz o `BuildingBlocks.Core` como dependência. |

```bash
dotnet add package BuildingBlocks.Core.AspNetCore   # APIs
dotnet add package BuildingBlocks.Core              # demais projetos
```

Requer .NET 10.

## Início rápido

```csharp
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();          // se usar controllers
builder.Services.AddApiErrorHandling();     // 1. registra o tratamento de erros

var app = builder.Build();

app.UseApiErrorHandling();                  // 2. primeiro middleware do pipeline
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.MapGet("/orders/{id:guid}", async (Guid id, OrderService service) =>
    (await service.FindAsync(id)).ToApiResult());   // 3. Result → ApiResponse

app.Run();
```

```csharp
public sealed class OrderService(AppDbContext db)
{
    public async Task<Result<OrderDto>> FindAsync(Guid id)
    {
        var order = await db.Orders.FindAsync(id);
        return order is null
            ? Error.NotFound("Pedido não encontrado.", "Order.NotFound")
            : order.ToDto();
    }
}
```

Pronto: sucesso, erro de negócio, validação, exceção não tratada, 404 de rota e 401 de autenticação passam a responder **no mesmo formato**.

## ApiResponse: o formato padrão

Sucesso:

```json
{
  "success": true,
  "data": { "id": "3f2a...", "total": 150.0 },
  "errors": [],
  "traceId": "4bf92f3577b34da6a3ce929d0e0e4736"
}
```

Erro:

```json
{
  "success": false,
  "message": "Um ou mais erros de validação ocorreram.",
  "errors": [
    { "code": "Validation", "message": "O nome é obrigatório.", "field": "Name" },
    { "code": "Customer.InvalidEmail", "message": "E-mail inválido.", "field": "Email" }
  ],
  "traceId": "4bf92f3577b34da6a3ce929d0e0e4736"
}
```

Paginado:

```json
{
  "success": true,
  "data": [ { "id": 21 }, { "id": 22 } ],
  "pagination": { "page": 2, "pageSize": 20, "totalCount": 45, "totalPages": 3, "hasPreviousPage": true, "hasNextPage": true },
  "errors": []
}
```

| Campo | Descrição |
|---|---|
| `success` | `true`/`false`. Sempre presente. |
| `data` | Dados retornados (apenas em `ApiResponse<T>`). |
| `message` | Mensagem geral. Sempre presente em erro; opcional em sucesso. |
| `errors` | Lista de `{ code, message, field?, detail? }`. Vazia em sucesso. |
| `pagination` | Apenas em respostas paginadas. |
| `traceId` | Trace id W3C da requisição (o mesmo dos logs/traces) ou, sem tracing, o `HttpContext.TraceIdentifier`. |

Os nomes dos campos são fixos (`[JsonPropertyName]`): não mudam com a configuração de JSON do serviço. Isso garante o mesmo contrato em todos os microserviços.

Fábricas:

```csharp
ApiResponse.Ok();                                  // sucesso sem dados
ApiResponse.Ok(dto, "Pedido criado.");             // sucesso com dados
ApiResponse.Paged(pagedResult);                    // sucesso paginado
ApiResponse.Fail("Mensagem", [new ApiError("Code", "Mensagem", "Campo")]);
ApiResponse.Fail(Error.Conflict("Já existe."));    // a partir de erro(s) de domínio
ApiResponse.FromResult(result);                    // a partir de Result / Result<T>
```

Regra da `message` em erro: com um erro, é a mensagem dele; com vários erros de validação, é `"Um ou mais erros de validação ocorreram."`; com tipos misturados, é `"Um ou mais erros ocorreram."`.

## Result pattern

Para fluxos **esperados** (validação, regra de negócio, recurso inexistente), retorne `Result`/`Result<T>` em vez de lançar exceção.

```csharp
public Result<Order> Cancel(Guid id)
{
    if (!_orders.TryGetValue(id, out var order))
        return Error.NotFound("Pedido não encontrado.", "Order.NotFound");   // Error → Result<T> (implícito)

    if (order.Status == OrderStatus.Shipped)
        return Error.BusinessRule("Pedido já enviado não pode ser cancelado.", "Order.AlreadyShipped");

    order.Cancel();
    return order;                                                           // T → Result<T> (implícito)
}
```

`Error` tem código, mensagem, tipo e (opcionalmente) campo. O **tipo** define o status HTTP:

| Fábrica | `ErrorType` | HTTP |
|---|---|---|
| `Error.Failure(msg)` | `Failure` | 400 |
| `Error.Validation(msg, field)` | `Validation` | 400 |
| `Error.Unauthorized()` | `Unauthorized` | 401 |
| `Error.Forbidden()` | `Forbidden` | 403 |
| `Error.NotFound(msg)` | `NotFound` | 404 |
| `Error.Conflict(msg)` | `Conflict` | 409 |
| `Error.BusinessRule(msg)` | `BusinessRule` | 422 |
| `Error.Unexpected()` | `Unexpected` | 500 |

Use códigos estáveis e específicos (`Order.NotFound`, `Customer.EmailAlreadyExists`): o front-end e outros serviços podem decidir com base neles. Sem código, o código é o nome do tipo (`NotFound`, `Validation`...).

Operações:

```csharp
result.IsSuccess / result.IsFailure / result.Error / result.Errors
result.Value                                   // lança InvalidOperationException se falhou
result.GetValueOrDefault(fallback)
result.GetValueOrThrow()                       // lança AppException com os erros
result.ThrowIfFailure()

result.Map(order => order.ToDto())             // transforma o valor
result.Bind(order => Pay(order))               // encadeia outra operação que pode falhar
result.Ensure(o => o.Total > 0, Error.Validation("Total deve ser positivo.", "Total"))
result.Tap(o => logger.LogInformation("Pedido {Id}", o.Id))
result.Match(onSuccess: o => ..., onFailure: errors => ...)

Result.Combine(ValidateName(n), ValidateEmail(e), ValidateAge(a));   // agrega erros de validações independentes
Result.Try(() => domainObject.DoSomething());                         // AppException → Result
```

## Exceções

Para quando lançar exceção é mais natural (camadas profundas, invariantes de domínio). O tratamento global converte cada uma no status certo.

| Exceção | HTTP | Exemplo |
|---|---|---|
| `ValidationException` | 400 | `throw new ValidationException("E-mail inválido.", "Email");` |
| `UnauthorizedException` | 401 | `throw new UnauthorizedException();` |
| `ForbiddenException` | 403 | `throw new ForbiddenException("Apenas administradores.");` |
| `NotFoundException` | 404 | `throw NotFoundException.For<Order>(id);` → `"Order '…' não encontrado(a)."`, código `Order.NotFound` |
| `ConflictException` | 409 | `throw new ConflictException("E-mail já cadastrado.", "Customer.EmailAlreadyExists");` |
| `BusinessRuleException` | 422 | `throw new BusinessRuleException("Saldo insuficiente.", "Account.InsufficientFunds");` |
| `AppException` | conforme `ErrorType` | `throw new AppException(error);` / `new AppException(errors)` |

`ValidationException` também aceita vários erros (`new ValidationException(errors)`) ou um dicionário `campo → mensagens`.

> Se o projeto também usa FluentValidation ou `System.ComponentModel.DataAnnotations`, resolva o nome com um alias:
> `using ValidationException = BuildingBlocks.Core.Exceptions.ValidationException;`

## Tratamento global de erros

`AddApiErrorHandling()` + `UseApiErrorHandling()` (pacote `BuildingBlocks.Core.AspNetCore`).

### O que é convertido

| Situação | Status | Resposta |
|---|---|---|
| `AppException` e derivadas | do `ErrorType` | erros da exceção |
| Exceção mapeada em `options.Map<T>` | o configurado | ver [Mapeando exceções](#mapeando-exceções) |
| `DataAnnotations.ValidationException` (`Validator.ValidateObject`) | 400 | erro por campo |
| `BadHttpRequestException` (corpo inválido, parâmetro obrigatório ausente, payload grande demais) | o da exceção | mensagem da exceção |
| Qualquer outra exceção | 500 | mensagem genérica; em Development, mensagem real + stack trace em `errors[0].detail` |
| Cliente abortou a requisição (`OperationCanceledException`) | 499 | sem corpo, log em Debug |
| Controllers `[ApiController]`: ModelState inválido | 400 | um erro por campo (`code: "Validation"`) |
| Controllers: `return NotFound()`, `Unauthorized()`... sem corpo | o do resultado | mensagem padrão em pt-BR |
| Minimal APIs: `Results.ValidationProblem`, `Results.Problem`, validação automática | o do problema | erros por campo / `title`/`detail` como mensagem |
| Respostas 4xx/5xx sem corpo (rota inexistente, 405, 401/403 do middleware de auth) | o da resposta | mensagem padrão em pt-BR |

Os códigos gerados a partir de status seguem o reason phrase sem espaços: `NotFound`, `Unauthorized`, `MethodNotAllowed`, `Conflict`... (500 → `Unexpected`).

> **Ordem do pipeline:** `UseApiErrorHandling()` deve ser o primeiro middleware, para capturar exceções de todos os outros.

### Opções

```csharp
builder.Services.AddApiErrorHandling(options =>
{
    options.IncludeExceptionDetails = false;     // padrão: null = só em Development
    options.UnexpectedErrorMessage = "Erro interno. Contate o suporte.";
    options.ValidationErrorMessage = "Dados inválidos.";
    options.ClientErrorLogLevel = LogLevel.Warning;   // padrão: Information
    options.ConvertProblemDetails = true;        // false = mantém ProblemDetails (RFC 9457) para Results.Problem/status pages
});
```

### Mapeando exceções

Exceções de bibliotecas que você não controla. O mapeamento vale para a exceção **e suas derivadas**; o tipo mais específico vence.

```csharp
builder.Services.AddApiErrorHandling(options => options
    // status + código; a mensagem é exception.Message
    .Map<DbUpdateConcurrencyException>(StatusCodes.Status409Conflict, "Concurrency")
    // para um Error: o status vem do ErrorType
    .Map<KeyNotFoundException>(ex => Error.NotFound(ex.Message))
    // controle total do status e do corpo
    .Map<HttpServiceException>(ex => ErrorResponse.Create(StatusCodes.Status502BadGateway, "Serviço de pagamento indisponível.", "Payment.Unavailable")));
```

> A mensagem da exceção vai para o cliente nos mapeamentos por status. Mapeie só exceções com mensagens seguras.

### Logs

| Situação | Nível | Exceção no log |
|---|---|---|
| 5xx | `Error` | sim (stack trace) |
| 4xx vindos de exceção | `ClientErrorLogLevel` (padrão `Information`) | não; registra método, path, status, código e mensagem |
| Requisição abortada pelo cliente | `Debug` | não |

## Result em endpoints

Minimal APIs (`IResult`):

```csharp
app.MapGet("/products/{id:int}", (int id, ProductService s) => s.Find(id).ToApiResult());
app.MapPost("/products", (CreateProduct cmd, ProductService s) =>
    s.Create(cmd).ToCreatedApiResult(p => $"/products/{p.Id}"));                 // 201 + Location
app.MapDelete("/products/{id:int}", (int id, ProductService s) =>
    s.Delete(id).ToApiResult(StatusCodes.Status204NoContent));                     // 204 sem corpo
```

Controllers (`IActionResult`):

```csharp
[HttpGet("{id:int}")]
public IActionResult Get(int id) => _service.Find(id).ToActionResult();

[HttpPost]
public IActionResult Create(CreateProduct cmd) =>
    _service.Create(cmd).ToCreatedActionResult(p => Url.Action(nameof(Get), new { id = p.Id })!);
```

Em falha, o status vem do `ErrorType` do primeiro erro, e o corpo é um `ApiResponse` de erro.

## Paginação

```csharp
// Parâmetros da query string: ?page=2&pageSize=20 (page mínimo 1; pageSize entre 1 e 100)
app.MapGet("/products", async ([AsParameters] PageRequest page, AppDbContext db, CancellationToken ct) =>
{
    var query = db.Products.OrderBy(p => p.Name);

    var total = await query.CountAsync(ct);
    var items = await query.Paginate(page).Select(p => p.ToDto()).ToListAsync(ct);

    return Results.Ok(ApiResponse.Paged(items.ToPagedResult(page, total)));
});
```

Em controllers, use `[FromQuery] PageRequest paging`. **Não** nomeie o parâmetro como `page`: o MVC trataria `?page=` como prefixo e procuraria `page.Page`.

- `PagedResult<T>`: `Items`, `Page`, `PageSize`, `TotalCount`, `TotalPages`, `HasPreviousPage`, `HasNextPage`, `Map(...)`.
- `query.Paginate(request)`: `Skip`/`Take` no `IQueryable`.
- `query.ToPagedResult(request)` (síncrono) e `list.ToPagedResult(page, pageSize)` (em memória).

## Extensions

Todas em `using BuildingBlocks.Core.Extensions;`.

### String

| Método | Exemplo |
|---|---|
| `HasValue()` / `IsNullOrEmpty()` / `IsNullOrWhiteSpace()` | `if (name.HasValue())` (com análise de nulidade) |
| `TrimToNull()` | `"  "` → `null`, `" x "` → `"x"` |
| `EqualsIgnoreCase(b)` / `ContainsIgnoreCase(t)` | comparação ordinal sem caixa |
| `Truncate(max, suffix)` | `"Building blocks".Truncate(10, "...")` → `"Buildin..."` |
| `RemoveDiacritics()` | `"Ação é Pública"` → `"Acao e Publica"` |
| `ToSlug()` | `"Café com Leite & Pão!"` → `"cafe-com-leite-pao"` |
| `OnlyDigits()` | `"(11) 98765-4321"` → `"11987654321"` |
| `ToCamelCase()` / `ToPascalCase()` / `ToSnakeCase()` / `ToKebabCase()` | `"HTTPServerError"` → `httpServerError` / `HttpServerError` / `http_server_error` / `http-server-error` |
| `ToTitleCase(culture)` | `"JOÃO DA SILVA"` → `"João Da Silva"` |
| `Mask(visibleStart, visibleEnd)` | `"4111111111111111".Mask(0, 4)` → `"************1111"` |
| `MaskEmail()` | `"joao.silva@empresa.com"` → `"j***@empresa.com"` (LGPD em logs) |
| `IsValidEmail()` | `"joao@empresa.com.br"` → `true` |
| `ParseOrNull<T>()` / `ParseOrDefault<T>(fallback)` | `"10.5".ParseOrNull<decimal>()`, `"x".ParseOrDefault(0)`: qualquer `IParsable<T>` (int, decimal, Guid, DateOnly...), cultura invariante por padrão |
| `ToEnum<T>()` / `ToEnumOrNull<T>()` | `"active".ToEnum<Status>()` (aceita só valores definidos) |
| `ToBase64()` / `FromBase64()` | UTF-8 por padrão |

### CPF e CNPJ

Aceitam valores com ou sem pontuação. O **CNPJ alfanumérico** (em vigor desde julho/2026) é suportado.

```csharp
"529.982.247-25".IsValidCpf();          // true
"12.ABC.345/01DE-35".IsValidCnpj();     // true (alfanumérico)
"529.982.247-25".NormalizeCpf();        // "52998224725"  (null se inválido): use para persistir
"12.abc.345/01de-35".NormalizeCnpj();   // "12ABC34501DE35"
"52998224725".FormatCpf();              // "529.982.247-25"
"11222333000181".FormatCnpj();          // "11.222.333/0001-81"
```

### Números

| Método | Exemplo |
|---|---|
| `RoundTo(decimals)` | `2.345m.RoundTo()` → `2.35` (arredondamento "escolar", não bancário) |
| `ToCurrency(culture)` | `1234.5m.ToCurrency(new CultureInfo("pt-BR"))` → `"R$ 1.234,50"` |
| `PercentageOf(total)` | `25m.PercentageOf(200)` → `12.5` |
| `ApplyPercentage(pct)` | `200m.ApplyPercentage(10)` → `20` |
| `IsPositive()` / `IsNegative()` / `IsZero()` | qualquer tipo numérico (`INumber<T>`) |
| `IsEven()` / `IsOdd()` | qualquer inteiro |
| `ToFileSize()` | `1536L.ToFileSize()` → `"1.5 KB"` |
| `IsBetween(min, max)` / `Clamp(min, max)` | qualquer `IComparable<T>` (números, datas, strings) |

### Datas

`DateTime` (preserva o `Kind`) e `DateOnly`:

| Método | Exemplo |
|---|---|
| `StartOfDay()` / `EndOfDay()` | `23:59:59.9999999` |
| `StartOfWeek(first)` / `EndOfWeek(first)` | padrão: segunda-feira |
| `StartOfMonth()` / `EndOfMonth()` / `StartOfYear()` / `EndOfYear()` | |
| `IsWeekend()` / `IsWeekday()` / `IsBusinessDay(holidays)` | |
| `AddBusinessDays(n, holidays)` | sexta + 1 → segunda; negativos subtraem |
| `CountBusinessDaysUntil(end, holidays)` | inverso de `AddBusinessDays` |
| `Age(on)` | idade em anos completos (29/02 completa ano em 01/03, art. 132 do Código Civil) |
| `ToTimeZone("America/Sao_Paulo")` | também em `DateTimeOffset`; `Unspecified` é tratado como UTC |
| `TruncateTo(TimeSpan)` | `now.TruncateTo(TimeSpan.FromSeconds(1))` |
| `ToIso8601()` / `ToUnixTimeSeconds()` / `ToUnixTimeMilliseconds()` | |
| `ToDateOnly()` / `ToTimeOnly()` | |

```csharp
var holidays = new HashSet<DateOnly> { new(2026, 12, 25), new(2027, 1, 1) };
var dueDate = DateOnly.FromDateTime(DateTime.Today).AddBusinessDays(5, holidays);
```

### Coleções e IQueryable

| Método | Exemplo |
|---|---|
| `IsNullOrEmpty()` / `HasItems()` | sem enumerar coleções materializadas |
| `EmptyIfNull()` | `foreach (var x in list.EmptyIfNull())` |
| `WhereNotNull()` | remove nulos (referência e `Nullable<T>`) |
| `WhereIf(condition, predicate)` | filtros opcionais, em memória e em `IQueryable` (EF Core) |
| `JoinToString(", ")` | `[1, 2, 3]` → `"1, 2, 3"` |
| `Paginate(request)` / `ToPagedResult(...)` | ver [Paginação](#paginação) |

```csharp
var query = db.Products
    .WhereIf(filter.Name.HasValue(), p => p.Name.Contains(filter.Name!))
    .WhereIf(filter.MinPrice is not null, p => p.Price >= filter.MinPrice);
```

### Enum, Guid e JSON

```csharp
public enum OrderStatus
{
    [Description("Aguardando pagamento")] Pending,
    [Display(Name = "Pago")] Paid,
}

OrderStatus.Pending.GetDescription();   // "Aguardando pagamento" (Display > Description > nome; com cache)

id.IsEmpty();                           // Guid.Empty
nullableId.IsNullOrEmpty();

order.ToJson();                         // System.Text.Json, padrão Web (camelCase)
json.FromJson<Order>();
```

## Consumindo a API com BuildingBlocks.Http

Serviços que chamam outros serviços padronizados podem ler o envelope diretamente:

```csharp
var result = await client.Request($"orders/{id}").GetAsync<ApiResponse<OrderDto>>(ct);

if (result.IsFailure)
{
    var body = result.Error.ReadContentAs<ApiResponse>();   // erro no mesmo formato
    logger.LogWarning("Falha: {Code} {Message}", body?.Errors.FirstOrDefault()?.Code, body?.Message);
}
```
