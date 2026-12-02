using System.Diagnostics.CodeAnalysis;
using BuildingBlocks.Core.Exceptions;

namespace BuildingBlocks.Core.Results;

/// <summary>
/// Resultado de uma operação sem valor de retorno: sucesso ou uma lista (não vazia) de <see cref="Results.Error"/>.
/// </summary>
/// <remarks>
/// Use para fluxos esperados (validação, regra de negócio, recurso inexistente) sem lançar exceções.
/// Um <see cref="Results.Error"/> converte implicitamente em <see cref="Result"/>: <c>return Error.NotFound("...");</c>.
/// </remarks>
public class Result
{
    private static readonly Result SuccessResult = new([]);

    /// <summary>Cria um resultado. Lista vazia significa sucesso.</summary>
    protected Result(IReadOnlyList<Error> errors)
    {
        Errors = errors;
    }

    /// <summary>Erros da operação; vazio em caso de sucesso.</summary>
    public IReadOnlyList<Error> Errors { get; }

    /// <summary>Primeiro erro; <c>null</c> em caso de sucesso.</summary>
    public Error? Error => Errors.Count > 0 ? Errors[0] : null;

    /// <summary>Indica se a operação foi bem-sucedida.</summary>
    [MemberNotNullWhen(false, nameof(Error))]
    public bool IsSuccess => Errors.Count == 0;

    /// <summary>Indica se a operação falhou.</summary>
    [MemberNotNullWhen(true, nameof(Error))]
    public bool IsFailure => Errors.Count > 0;

    /// <summary>Resultado de sucesso.</summary>
    public static Result Success() => SuccessResult;

    /// <summary>Resultado de sucesso com valor.</summary>
    public static Result<T> Success<T>(T value) => new(value, []);

    /// <summary>Resultado de falha com um erro.</summary>
    public static Result Failure(Error error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return new Result([error]);
    }

    /// <summary>Resultado de falha com vários erros (ex.: validação de vários campos).</summary>
    public static Result Failure(IEnumerable<Error> errors) => new(ToErrorList(errors));

    /// <summary>Resultado de falha tipado com um erro.</summary>
    public static Result<T> Failure<T>(Error error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return new Result<T>(default, [error]);
    }

    /// <summary>Resultado de falha tipado com vários erros.</summary>
    public static Result<T> Failure<T>(IEnumerable<Error> errors) => new(default, ToErrorList(errors));

    /// <summary>Executa <paramref name="action"/> e converte <see cref="AppException"/> em falha.</summary>
    public static Result Try(Action action)
    {
        ArgumentNullException.ThrowIfNull(action);
        try
        {
            action();
            return Success();
        }
        catch (AppException ex)
        {
            return new Result(ex.Errors);
        }
    }

    /// <summary>
    /// Combina vários resultados: sucesso se todos forem sucesso; caso contrário, falha com todos os erros.
    /// Útil para agregar validações independentes.
    /// </summary>
    public static Result Combine(params IEnumerable<Result> results)
    {
        ArgumentNullException.ThrowIfNull(results);
        var errors = results.SelectMany(r => r.Errors).ToArray();
        return errors.Length == 0 ? Success() : new Result(errors);
    }

    /// <summary>Converte um <see cref="Results.Error"/> em resultado de falha.</summary>
    public static implicit operator Result(Error error) => Failure(error);

    /// <summary>Alternativa nomeada ao operador implícito.</summary>
    public static Result FromError(Error error) => Failure(error);

    /// <summary>Lança <see cref="AppException"/> com os erros, se a operação falhou.</summary>
    public void ThrowIfFailure()
    {
        if (IsFailure)
        {
            throw new AppException(Errors);
        }
    }

    /// <summary>Executa <paramref name="onSuccess"/> ou <paramref name="onFailure"/> conforme o resultado.</summary>
    public TOut Match<TOut>(Func<TOut> onSuccess, Func<IReadOnlyList<Error>, TOut> onFailure)
    {
        ArgumentNullException.ThrowIfNull(onSuccess);
        ArgumentNullException.ThrowIfNull(onFailure);
        return IsSuccess ? onSuccess() : onFailure(Errors);
    }

    /// <summary>Encadeia outra operação, executada apenas em caso de sucesso.</summary>
    public Result Bind(Func<Result> next)
    {
        ArgumentNullException.ThrowIfNull(next);
        return IsSuccess ? next() : this;
    }

    /// <summary>Produz um valor em caso de sucesso, preservando os erros em caso de falha.</summary>
    public Result<TOut> Map<TOut>(Func<TOut> map)
    {
        ArgumentNullException.ThrowIfNull(map);
        return IsSuccess ? Success(map()) : Failure<TOut>(Errors);
    }

    /// <inheritdoc />
    public override string ToString() => IsSuccess ? "Success" : $"Failure: {string.Join("; ", Errors)}";

    private static Error[] ToErrorList(IEnumerable<Error> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);
        var list = errors.ToArray();
        if (list.Length == 0)
        {
            throw new ArgumentException("Uma falha precisa de pelo menos um erro.", nameof(errors));
        }

        return list;
    }
}

/// <summary>
/// Resultado de uma operação que produz um <typeparamref name="T"/> em caso de sucesso.
/// </summary>
/// <remarks>
/// Converte implicitamente a partir do valor e de <see cref="Results.Error"/>:
/// <code>
/// public Result&lt;Order&gt; Find(Guid id) =&gt; orders.TryGetValue(id, out var o) ? o : Error.NotFound("Pedido não encontrado.");
/// </code>
/// </remarks>
public sealed class Result<T> : Result
{
    private readonly T? _value;

    internal Result(T? value, IReadOnlyList<Error> errors)
        : base(errors)
    {
        _value = value;
    }

    /// <summary>Valor da operação. Lança <see cref="InvalidOperationException"/> se a operação falhou.</summary>
    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException($"Não é possível acessar o valor de um resultado com falha ({Error}).");

    /// <summary>Converte um valor em resultado de sucesso.</summary>
    public static implicit operator Result<T>(T value) => new(value, []);

    /// <summary>Converte um <see cref="Results.Error"/> em resultado de falha.</summary>
    public static implicit operator Result<T>(Error error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return new(default, [error]);
    }

    /// <summary>Alternativa nomeada ao operador implícito.</summary>
#pragma warning disable CA1000 // Alternativa nomeada exigida pelo CA2225.
    public static Result<T> FromValue(T value) => new(value, []);
#pragma warning restore CA1000

    /// <summary>Retorna o valor ou <paramref name="fallback"/> se a operação falhou.</summary>
    public T? GetValueOrDefault(T? fallback = default) => IsSuccess ? _value : fallback;

    /// <summary>Retorna o valor ou lança <see cref="AppException"/> com os erros.</summary>
    public T GetValueOrThrow()
    {
        ThrowIfFailure();
        return _value!;
    }

    /// <summary>Executa <paramref name="onSuccess"/> ou <paramref name="onFailure"/> conforme o resultado.</summary>
    public TOut Match<TOut>(Func<T, TOut> onSuccess, Func<IReadOnlyList<Error>, TOut> onFailure)
    {
        ArgumentNullException.ThrowIfNull(onSuccess);
        ArgumentNullException.ThrowIfNull(onFailure);
        return IsSuccess ? onSuccess(_value!) : onFailure(Errors);
    }

    /// <summary>Transforma o valor em caso de sucesso, preservando os erros em caso de falha.</summary>
    public Result<TOut> Map<TOut>(Func<T, TOut> map)
    {
        ArgumentNullException.ThrowIfNull(map);
        return IsSuccess ? Success(map(_value!)) : Failure<TOut>(Errors);
    }

    /// <summary>Encadeia outra operação que também pode falhar.</summary>
    public Result<TOut> Bind<TOut>(Func<T, Result<TOut>> next)
    {
        ArgumentNullException.ThrowIfNull(next);
        return IsSuccess ? next(_value!) : Failure<TOut>(Errors);
    }

    /// <summary>Encadeia outra operação sem valor que também pode falhar.</summary>
    public Result Bind(Func<T, Result> next)
    {
        ArgumentNullException.ThrowIfNull(next);
        return IsSuccess ? next(_value!) : this;
    }

    /// <summary>Valida o valor: retorna falha com <paramref name="error"/> se <paramref name="predicate"/> for falso.</summary>
    public Result<T> Ensure(Func<T, bool> predicate, Error error)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        ArgumentNullException.ThrowIfNull(error);
        return IsFailure || predicate(_value!) ? this : Failure<T>(error);
    }

    /// <summary>Executa um efeito colateral em caso de sucesso (ex.: log) e retorna o próprio resultado.</summary>
    public Result<T> Tap(Action<T> action)
    {
        ArgumentNullException.ThrowIfNull(action);
        if (IsSuccess)
        {
            action(_value!);
        }

        return this;
    }
}
