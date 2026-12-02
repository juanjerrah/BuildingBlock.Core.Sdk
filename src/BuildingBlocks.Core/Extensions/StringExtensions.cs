using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace BuildingBlocks.Core.Extensions;

/// <summary>Extensions para <see cref="string"/>.</summary>
public static partial class StringExtensions
{
    /// <summary>Atalho para <see cref="string.IsNullOrEmpty(string?)"/>.</summary>
    public static bool IsNullOrEmpty([NotNullWhen(false)] this string? value) => string.IsNullOrEmpty(value);

    /// <summary>Atalho para <see cref="string.IsNullOrWhiteSpace(string?)"/>.</summary>
    public static bool IsNullOrWhiteSpace([NotNullWhen(false)] this string? value) => string.IsNullOrWhiteSpace(value);

    /// <summary>Indica se a string tem algum caractere que não seja espaço.</summary>
    public static bool HasValue([NotNullWhen(true)] this string? value) => !string.IsNullOrWhiteSpace(value);

    /// <summary>Retorna <c>null</c> se a string for nula, vazia ou só espaços; caso contrário, a string sem espaços nas pontas.</summary>
    public static string? TrimToNull(this string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    /// <summary>Compara ignorando maiúsculas/minúsculas (ordinal).</summary>
    public static bool EqualsIgnoreCase(this string? value, string? other) =>
        string.Equals(value, other, StringComparison.OrdinalIgnoreCase);

    /// <summary>Verifica se contém <paramref name="term"/> ignorando maiúsculas/minúsculas (ordinal).</summary>
    public static bool ContainsIgnoreCase(this string? value, string term)
    {
        ArgumentNullException.ThrowIfNull(term);
        return value?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false;
    }

    /// <summary>
    /// Limita a string a <paramref name="maxLength"/> caracteres, incluindo o <paramref name="suffix"/>.
    /// Ex.: <c>"Building blocks".Truncate(10, "...")</c> → <c>"Buildin..."</c>.
    /// </summary>
    [return: NotNullIfNotNull(nameof(value))]
    public static string? Truncate(this string? value, int maxLength, string suffix = "")
    {
        ArgumentNullException.ThrowIfNull(suffix);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxLength, suffix.Length);

        if (value is null || value.Length <= maxLength)
        {
            return value;
        }

        var cut = maxLength - suffix.Length;
        if (cut > 0 && char.IsHighSurrogate(value[cut - 1]))
        {
            cut--; // não quebra emojis/surrogate pairs ao meio
        }

        return string.Concat(value.AsSpan(0, cut), suffix);
    }

    /// <summary>Remove acentos e cedilha. Ex.: <c>"Ação é Pública"</c> → <c>"Acao e Publica"</c>.</summary>
    public static string RemoveDiacritics(this string value)
    {
        ArgumentNullException.ThrowIfNull(value);

        var normalized = value.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(normalized.Length);
        foreach (var c in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(c);
            }
        }

        return builder.ToString().Normalize(NormalizationForm.FormC);
    }

    /// <summary>
    /// Gera um slug para URLs. Ex.: <c>"Café com Leite &amp; Pão!"</c> → <c>"cafe-com-leite-pao"</c>.
    /// </summary>
    public static string ToSlug(this string value, char separator = '-')
    {
        ArgumentNullException.ThrowIfNull(value);

        var builder = new StringBuilder(value.Length);
        var pendingSeparator = false;
        foreach (var c in value.RemoveDiacritics())
        {
            if (char.IsAsciiLetterOrDigit(c))
            {
                if (pendingSeparator && builder.Length > 0)
                {
                    builder.Append(separator);
                }

                builder.Append(char.ToLowerInvariant(c));
                pendingSeparator = false;
            }
            else
            {
                pendingSeparator = true;
            }
        }

        return builder.ToString();
    }

    /// <summary>Mantém apenas os dígitos. Ex.: <c>"(11) 98765-4321"</c> → <c>"11987654321"</c>.</summary>
    public static string OnlyDigits(this string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return string.Create(value.Count(char.IsAsciiDigit), value, static (span, source) =>
        {
            var i = 0;
            foreach (var c in source)
            {
                if (char.IsAsciiDigit(c))
                {
                    span[i++] = c;
                }
            }
        });
    }

    /// <summary>Converte para camelCase. Ex.: <c>"order_id"</c>, <c>"Order Id"</c> → <c>"orderId"</c>.</summary>
    public static string ToCamelCase(this string value)
    {
        var words = SplitWords(value);
        var builder = new StringBuilder(value.Length);
        for (var i = 0; i < words.Count; i++)
        {
            AppendWord(builder, words[i], capitalize: i > 0);
        }

        return builder.ToString();
    }

    /// <summary>Converte para PascalCase. Ex.: <c>"order_id"</c> → <c>"OrderId"</c>.</summary>
    public static string ToPascalCase(this string value)
    {
        var builder = new StringBuilder(value?.Length ?? 0);
        foreach (var word in SplitWords(value))
        {
            AppendWord(builder, word, capitalize: true);
        }

        return builder.ToString();
    }

    /// <summary>Converte para snake_case. Ex.: <c>"OrderId"</c>, <c>"HTTPServer"</c> → <c>"order_id"</c>, <c>"http_server"</c>.</summary>
    public static string ToSnakeCase(this string value) => JoinLower(value, '_');

    /// <summary>Converte para kebab-case. Ex.: <c>"OrderId"</c> → <c>"order-id"</c>.</summary>
    public static string ToKebabCase(this string value) => JoinLower(value, '-');

    /// <summary>
    /// Primeira letra de cada palavra em maiúscula. Ex.: <c>"JOÃO DA SILVA"</c> → <c>"João Da Silva"</c>.
    /// </summary>
    public static string ToTitleCase(this string value, CultureInfo? culture = null)
    {
        ArgumentNullException.ThrowIfNull(value);
        culture ??= CultureInfo.CurrentCulture;
        return culture.TextInfo.ToTitleCase(value.ToLower(culture));
    }

    /// <summary>
    /// Mascara a string mantendo visíveis os primeiros <paramref name="visibleStart"/> e os últimos
    /// <paramref name="visibleEnd"/> caracteres. Ex.: <c>"4111111111111111".Mask(0, 4)</c> → <c>"************1111"</c>.
    /// Se não sobrar nada para mascarar, mascara tudo (para não expor valores curtos).
    /// </summary>
    public static string Mask(this string value, int visibleStart = 0, int visibleEnd = 4, char maskChar = '*')
    {
        ArgumentNullException.ThrowIfNull(value);
        ArgumentOutOfRangeException.ThrowIfNegative(visibleStart);
        ArgumentOutOfRangeException.ThrowIfNegative(visibleEnd);

        if (visibleStart + visibleEnd >= value.Length)
        {
            return new string(maskChar, value.Length);
        }

        return string.Concat(
            value.AsSpan(0, visibleStart),
            new string(maskChar, value.Length - visibleStart - visibleEnd),
            value.AsSpan(value.Length - visibleEnd));
    }

    /// <summary>
    /// Mascara um e-mail para logs/telas (LGPD). Ex.: <c>"joao.silva@empresa.com"</c> → <c>"j***@empresa.com"</c>.
    /// Valores que não são e-mail são totalmente mascarados.
    /// </summary>
    public static string MaskEmail(this string value)
    {
        ArgumentNullException.ThrowIfNull(value);

        var at = value.LastIndexOf('@');
        return at <= 0 || at == value.Length - 1
            ? new string('*', value.Length)
            : string.Concat(value.AsSpan(0, 1), "***", value.AsSpan(at));
    }

    /// <summary>Validação pragmática de e-mail (formato <c>local@dominio.tld</c>, até 254 caracteres).</summary>
    public static bool IsValidEmail([NotNullWhen(true)] this string? value) =>
        value is { Length: > 0 and <= 254 } && EmailRegex().IsMatch(value);

    /// <summary>
    /// Converte para <typeparamref name="T"/> (int, decimal, Guid, DateTime, ...) ou retorna <c>null</c> se não for possível.
    /// Usa <see cref="CultureInfo.InvariantCulture"/> por padrão. Ex.: <c>"10.5".ParseOrNull&lt;decimal&gt;()</c>.
    /// </summary>
    public static T? ParseOrNull<T>(this string? value, IFormatProvider? provider = null)
        where T : struct, IParsable<T> =>
        T.TryParse(value, provider ?? CultureInfo.InvariantCulture, out var result) ? result : null;

    /// <summary>
    /// Converte para <typeparamref name="T"/> ou retorna <paramref name="defaultValue"/> se não for possível.
    /// Usa <see cref="CultureInfo.InvariantCulture"/> por padrão. Ex.: <c>"abc".ParseOrDefault(0)</c> → <c>0</c>.
    /// </summary>
    public static T ParseOrDefault<T>(this string? value, T defaultValue = default!, IFormatProvider? provider = null)
        where T : IParsable<T> =>
        T.TryParse(value, provider ?? CultureInfo.InvariantCulture, out var result) ? result : defaultValue;

    /// <summary>
    /// Converte para o enum <typeparamref name="TEnum"/> pelo nome (ou valor numérico definido).
    /// Lança <see cref="ArgumentException"/> se o valor não existir no enum.
    /// </summary>
    public static TEnum ToEnum<TEnum>(this string value, bool ignoreCase = true)
        where TEnum : struct, Enum =>
        value.ToEnumOrNull<TEnum>(ignoreCase)
        ?? throw new ArgumentException($"'{value}' não é um valor válido de {typeof(TEnum).Name}.", nameof(value));

    /// <summary>Converte para o enum <typeparamref name="TEnum"/> ou retorna <c>null</c> se o valor não existir.</summary>
    public static TEnum? ToEnumOrNull<TEnum>(this string? value, bool ignoreCase = true)
        where TEnum : struct, Enum
    {
        if (string.IsNullOrWhiteSpace(value) || !Enum.TryParse<TEnum>(value.Trim(), ignoreCase, out var result))
        {
            return null;
        }

        // Enum.TryParse aceita qualquer número ("42"); só aceitamos valores definidos (ou combinações em [Flags]).
        var isFlags = typeof(TEnum).IsDefined(typeof(FlagsAttribute), inherit: false);
        return isFlags || Enum.IsDefined(result) ? result : null;
    }

    /// <summary>Codifica em Base64 (UTF-8 por padrão).</summary>
    public static string ToBase64(this string value, Encoding? encoding = null)
    {
        ArgumentNullException.ThrowIfNull(value);
        return Convert.ToBase64String((encoding ?? Encoding.UTF8).GetBytes(value));
    }

    /// <summary>Decodifica de Base64 (UTF-8 por padrão).</summary>
    public static string FromBase64(this string value, Encoding? encoding = null)
    {
        ArgumentNullException.ThrowIfNull(value);
        return (encoding ?? Encoding.UTF8).GetString(Convert.FromBase64String(value));
    }

    [GeneratedRegex(@"^[^@\s]+@[^@\s.]+(\.[^@\s.]+)+$", RegexOptions.CultureInvariant)]
    private static partial Regex EmailRegex();

    private static string JoinLower(string value, char separator) =>
        string.Join(separator, SplitWords(value).Select(w => w.ToLowerInvariant()));

    private static void AppendWord(StringBuilder builder, string word, bool capitalize)
    {
        builder.Append(capitalize ? char.ToUpperInvariant(word[0]) : char.ToLowerInvariant(word[0]));
        builder.Append(word.AsSpan(1).ToString().ToLowerInvariant());
    }

    /// <summary>
    /// Separa em palavras por caracteres não alfanuméricos e por transições de caixa
    /// (<c>orderId</c> → order|Id, <c>HTTPServer</c> → HTTP|Server).
    /// </summary>
    private static List<string> SplitWords(string? value)
    {
        ArgumentNullException.ThrowIfNull(value);

        var words = new List<string>();
        var start = -1;
        for (var i = 0; i < value.Length; i++)
        {
            var c = value[i];
            if (!char.IsLetterOrDigit(c))
            {
                if (start >= 0)
                {
                    words.Add(value[start..i]);
                    start = -1;
                }

                continue;
            }

            if (start >= 0 && char.IsUpper(c))
            {
                var previous = value[i - 1];
                var nextIsLower = i + 1 < value.Length && char.IsLower(value[i + 1]);
                if (char.IsLower(previous) || char.IsDigit(previous) || (char.IsUpper(previous) && nextIsLower))
                {
                    words.Add(value[start..i]);
                    start = i;
                }
            }

            if (start < 0)
            {
                start = i;
            }
        }

        if (start >= 0)
        {
            words.Add(value[start..]);
        }

        return words;
    }
}
