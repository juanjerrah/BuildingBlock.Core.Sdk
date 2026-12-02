using System.Diagnostics.CodeAnalysis;

namespace BuildingBlocks.Core.Extensions;

/// <summary>
/// Validação e formatação de documentos brasileiros: CPF e CNPJ (numérico e alfanumérico).
/// </summary>
/// <remarks>
/// Aceita valores com ou sem pontuação (<c>.</c>, <c>-</c>, <c>/</c> e espaços). Qualquer outro caractere torna o valor inválido.
/// O CNPJ alfanumérico (IN RFB nº 2.229/2024, em vigor desde julho de 2026) é suportado: as 12 primeiras
/// posições aceitam letras e números, e os 2 dígitos verificadores continuam numéricos.
/// </remarks>
public static class DocumentExtensions
{
    private const int CpfLength = 11;
    private const int CnpjLength = 14;
    private static readonly int[] CnpjWeights = [6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2];

    /// <summary>Valida um CPF (dígitos verificadores e sequências repetidas).</summary>
    public static bool IsValidCpf([NotNullWhen(true)] this string? value) => value.NormalizeCpf() is not null;

    /// <summary>Valida um CNPJ numérico ou alfanumérico.</summary>
    public static bool IsValidCnpj([NotNullWhen(true)] this string? value) => value.NormalizeCnpj() is not null;

    /// <summary>Retorna o CPF só com dígitos, ou <c>null</c> se for inválido. Ideal para persistir.</summary>
    public static string? NormalizeCpf(this string? value)
    {
        var cpf = Strip(value, CpfLength, allowLetters: false);
        if (cpf is null || IsRepeated(cpf))
        {
            return null;
        }

        return CpfDigit(cpf, 9) == cpf[9] - '0' && CpfDigit(cpf, 10) == cpf[10] - '0' ? cpf : null;
    }

    /// <summary>Retorna o CNPJ sem pontuação e em maiúsculas, ou <c>null</c> se for inválido. Ideal para persistir.</summary>
    public static string? NormalizeCnpj(this string? value)
    {
        var cnpj = Strip(value, CnpjLength, allowLetters: true);
        if (cnpj is null || !char.IsAsciiDigit(cnpj[12]) || !char.IsAsciiDigit(cnpj[13]) || IsRepeated(cnpj))
        {
            return null;
        }

        return CnpjDigit(cnpj, 12) == cnpj[12] - '0' && CnpjDigit(cnpj, 13) == cnpj[13] - '0' ? cnpj : null;
    }

    /// <summary>
    /// Formata como <c>000.000.000-00</c>. Se o valor não tiver 11 dígitos, retorna-o sem alteração.
    /// Não valida os dígitos verificadores (use <see cref="IsValidCpf"/>).
    /// </summary>
    [return: NotNullIfNotNull(nameof(value))]
    public static string? FormatCpf(this string? value)
    {
        var cpf = Strip(value, CpfLength, allowLetters: false);
        return cpf is null ? value : $"{cpf[..3]}.{cpf[3..6]}.{cpf[6..9]}-{cpf[9..]}";
    }

    /// <summary>
    /// Formata como <c>00.000.000/0000-00</c> (também para CNPJ alfanumérico). Se o valor não tiver o formato
    /// de um CNPJ, retorna-o sem alteração. Não valida os dígitos verificadores (use <see cref="IsValidCnpj"/>).
    /// </summary>
    [return: NotNullIfNotNull(nameof(value))]
    public static string? FormatCnpj(this string? value)
    {
        var cnpj = Strip(value, CnpjLength, allowLetters: true);
        return cnpj is null ? value : $"{cnpj[..2]}.{cnpj[2..5]}.{cnpj[5..8]}/{cnpj[8..12]}-{cnpj[12..]}";
    }

    private static string? Strip(string? value, int length, bool allowLetters)
    {
        if (value is null)
        {
            return null;
        }

        Span<char> buffer = stackalloc char[length];
        var count = 0;
        foreach (var raw in value)
        {
            if (raw is '.' or '-' or '/' or ' ')
            {
                continue;
            }

            var c = char.ToUpperInvariant(raw);
            if (count == length || !(char.IsAsciiDigit(c) || (allowLetters && char.IsAsciiLetterUpper(c))))
            {
                return null;
            }

            buffer[count++] = c;
        }

        return count == length ? new string(buffer) : null;
    }

    private static bool IsRepeated(string value) => value.AsSpan().IndexOfAnyExcept(value[0]) < 0;

    private static int CpfDigit(string cpf, int length)
    {
        var sum = 0;
        for (var i = 0; i < length; i++)
        {
            sum += (cpf[i] - '0') * (length + 1 - i);
        }

        var remainder = sum % 11;
        return remainder < 2 ? 0 : 11 - remainder;
    }

    private static int CnpjDigit(string cnpj, int length)
    {
        // Valor de cada caractere = código ASCII - 48 ('0'..'9' → 0..9, 'A' → 17, 'Z' → 42).
        var weights = CnpjWeights.AsSpan(CnpjWeights.Length - length);
        var sum = 0;
        for (var i = 0; i < length; i++)
        {
            sum += (cnpj[i] - '0') * weights[i];
        }

        var remainder = sum % 11;
        return remainder < 2 ? 0 : 11 - remainder;
    }
}
