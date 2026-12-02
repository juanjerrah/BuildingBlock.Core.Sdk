using System.Collections.Concurrent;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace BuildingBlocks.Core.Extensions;

/// <summary>Extensions para enums.</summary>
public static class EnumExtensions
{
    private static readonly ConcurrentDictionary<(Type Type, string Name), string> Descriptions = new();

    /// <summary>
    /// Texto amigável do valor: <see cref="DisplayAttribute.Name"/>, depois <see cref="DescriptionAttribute"/>,
    /// e por fim o próprio nome. Ex.: <c>[Description("Aguardando pagamento")] Pending</c> → <c>"Aguardando pagamento"</c>.
    /// </summary>
    public static string GetDescription(this Enum value)
    {
        ArgumentNullException.ThrowIfNull(value);

        var type = value.GetType();
        var name = value.ToString();
        return Descriptions.GetOrAdd((type, name), static key =>
        {
            var field = key.Type.GetField(key.Name, BindingFlags.Public | BindingFlags.Static);
            return field?.GetCustomAttribute<DisplayAttribute>()?.GetName()
                ?? field?.GetCustomAttribute<DescriptionAttribute>()?.Description
                ?? key.Name;
        });
    }
}
