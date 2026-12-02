using System.Text.Json;

namespace BuildingBlocks.Core.Extensions;

/// <summary>Serialização JSON rápida (System.Text.Json, padrão Web: camelCase e case-insensitive na leitura).</summary>
public static class JsonExtensions
{
    private static readonly JsonSerializerOptions DefaultOptions = new(JsonSerializerDefaults.Web);

    /// <summary>Serializa o objeto (pelo tipo real em tempo de execução).</summary>
    public static string ToJson(this object? value, JsonSerializerOptions? options = null) =>
        JsonSerializer.Serialize(value, value?.GetType() ?? typeof(object), options ?? DefaultOptions);

    /// <summary>Desserializa a string JSON.</summary>
    public static T? FromJson<T>(this string json, JsonSerializerOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(json);
        return JsonSerializer.Deserialize<T>(json, options ?? DefaultOptions);
    }
}
