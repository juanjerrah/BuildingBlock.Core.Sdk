namespace BuildingBlocks.Core.Extensions;

/// <summary>Extensions para qualquer tipo comparável (números, datas, strings, ...).</summary>
public static class ComparableExtensions
{
    /// <summary>
    /// Indica se o valor está entre <paramref name="min"/> e <paramref name="max"/>.
    /// Ex.: <c>age.IsBetween(18, 65)</c>, <c>date.IsBetween(start, end, inclusive: false)</c>.
    /// </summary>
    public static bool IsBetween<T>(this T value, T min, T max, bool inclusive = true)
        where T : IComparable<T>
    {
        ArgumentNullException.ThrowIfNull(value);
        return inclusive
            ? value.CompareTo(min) >= 0 && value.CompareTo(max) <= 0
            : value.CompareTo(min) > 0 && value.CompareTo(max) < 0;
    }

    /// <summary>Limita o valor ao intervalo [<paramref name="min"/>, <paramref name="max"/>].</summary>
    public static T Clamp<T>(this T value, T min, T max)
        where T : IComparable<T>
    {
        ArgumentNullException.ThrowIfNull(value);
        if (min.CompareTo(max) > 0)
        {
            throw new ArgumentException($"{nameof(min)} não pode ser maior que {nameof(max)}.", nameof(min));
        }

        return value.CompareTo(min) < 0 ? min : value.CompareTo(max) > 0 ? max : value;
    }
}
