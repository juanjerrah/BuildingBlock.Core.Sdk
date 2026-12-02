using BuildingBlocks.Core.Results;

namespace BuildingBlocks.Core.Exceptions;

/// <summary>Recurso não encontrado (HTTP 404).</summary>
public class NotFoundException : AppException
{
    /// <summary>Cria a exceção.</summary>
    public NotFoundException(string message, string? code = null)
        : base(message, ErrorType.NotFound, code)
    {
    }

    /// <summary>
    /// Cria a exceção para uma entidade e chave. Ex.: <c>NotFoundException.For&lt;Order&gt;(id)</c> gera
    /// a mensagem "Order 'id' não encontrado(a)." e o código <c>Order.NotFound</c>.
    /// </summary>
    public static NotFoundException For<TEntity>(object key) =>
        new($"{typeof(TEntity).Name} '{key}' não encontrado(a).", $"{typeof(TEntity).Name}.NotFound");
}
