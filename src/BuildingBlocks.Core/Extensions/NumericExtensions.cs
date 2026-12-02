using System.Globalization;
using System.Numerics;

namespace BuildingBlocks.Core.Extensions;

/// <summary>Extensions para tipos numéricos.</summary>
public static class NumericExtensions
{
    private static readonly string[] SizeUnits = ["B", "KB", "MB", "GB", "TB", "PB", "EB"];

    /// <summary>Indica se o valor é maior que zero.</summary>
    public static bool IsPositive<T>(this T value) where T : INumber<T> => value > T.Zero;

    /// <summary>Indica se o valor é menor que zero.</summary>
    public static bool IsNegative<T>(this T value) where T : INumber<T> => value < T.Zero;

    /// <summary>Indica se o valor é zero.</summary>
    public static bool IsZero<T>(this T value) where T : INumber<T> => value == T.Zero;

    /// <summary>Indica se o inteiro é par.</summary>
    public static bool IsEven<T>(this T value) where T : IBinaryInteger<T> => T.IsEvenInteger(value);

    /// <summary>Indica se o inteiro é ímpar.</summary>
    public static bool IsOdd<T>(this T value) where T : IBinaryInteger<T> => T.IsOddInteger(value);

    /// <summary>
    /// Arredonda com <see cref="MidpointRounding.AwayFromZero"/> por padrão (o arredondamento "escolar":
    /// 2.345 → 2.35), diferente do padrão bancário de <see cref="Math.Round(decimal, int)"/>.
    /// </summary>
    public static decimal RoundTo(this decimal value, int decimals = 2, MidpointRounding mode = MidpointRounding.AwayFromZero) =>
        Math.Round(value, decimals, mode);

    /// <inheritdoc cref="RoundTo(decimal, int, MidpointRounding)"/>
    public static double RoundTo(this double value, int decimals = 2, MidpointRounding mode = MidpointRounding.AwayFromZero) =>
        Math.Round(value, decimals, mode);

    /// <summary>
    /// Formata como moeda na cultura informada (padrão: cultura atual).
    /// Ex.: <c>1234.5m.ToCurrency(new CultureInfo("pt-BR"))</c> → <c>"R$ 1.234,50"</c>.
    /// </summary>
    public static string ToCurrency(this decimal value, CultureInfo? culture = null) =>
        value.ToString("C", culture ?? CultureInfo.CurrentCulture);

    /// <summary>Quanto o valor representa, em %, de <paramref name="total"/>. Ex.: <c>25m.PercentageOf(200)</c> → <c>12.5</c>.</summary>
    public static decimal PercentageOf(this decimal value, decimal total) => total == 0 ? 0 : value / total * 100;

    /// <summary>Calcula <paramref name="percentage"/>% do valor. Ex.: <c>200m.ApplyPercentage(10)</c> → <c>20</c>.</summary>
    public static decimal ApplyPercentage(this decimal value, decimal percentage) => value * percentage / 100;

    /// <summary>
    /// Formata uma quantidade de bytes de forma legível (base 1024). Ex.: <c>1536L.ToFileSize()</c> → <c>"1.5 KB"</c>.
    /// Usa <see cref="CultureInfo.InvariantCulture"/> por padrão.
    /// </summary>
    public static string ToFileSize(this long bytes, int decimals = 1, IFormatProvider? provider = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(decimals);
        provider ??= CultureInfo.InvariantCulture;

        double size = Math.Abs((double)bytes);
        var unit = 0;
        while (size >= 1024 && unit < SizeUnits.Length - 1)
        {
            size /= 1024;
            unit++;
        }

        var formatted = Math.Round(size, unit == 0 ? 0 : decimals).ToString(provider);
        return $"{(bytes < 0 ? "-" : string.Empty)}{formatted} {SizeUnits[unit]}";
    }
}
