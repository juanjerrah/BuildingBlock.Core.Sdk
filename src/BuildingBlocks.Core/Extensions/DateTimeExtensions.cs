using System.Globalization;

namespace BuildingBlocks.Core.Extensions;

/// <summary>Extensions para <see cref="DateTime"/> e <see cref="DateTimeOffset"/>.</summary>
/// <remarks>Os métodos preservam o <see cref="DateTime.Kind"/> da data original.</remarks>
public static class DateTimeExtensions
{
    private static readonly TimeSpan LastTickOfDay = TimeSpan.FromDays(1) - TimeSpan.FromTicks(1);

    /// <summary>00:00:00.0000000 do dia.</summary>
    public static DateTime StartOfDay(this DateTime value) => value.Date;

    /// <summary>23:59:59.9999999 do dia.</summary>
    public static DateTime EndOfDay(this DateTime value) => value.Date.Add(LastTickOfDay);

    /// <summary>Início (00:00) do primeiro dia da semana (padrão: segunda-feira).</summary>
    public static DateTime StartOfWeek(this DateTime value, DayOfWeek firstDayOfWeek = DayOfWeek.Monday) =>
        value.Date.AddDays(-((7 + (value.DayOfWeek - firstDayOfWeek)) % 7));

    /// <summary>Fim (23:59:59.9999999) do último dia da semana.</summary>
    public static DateTime EndOfWeek(this DateTime value, DayOfWeek firstDayOfWeek = DayOfWeek.Monday) =>
        value.StartOfWeek(firstDayOfWeek).AddDays(6).EndOfDay();

    /// <summary>Início (00:00) do primeiro dia do mês.</summary>
    public static DateTime StartOfMonth(this DateTime value) => new(value.Year, value.Month, 1, 0, 0, 0, value.Kind);

    /// <summary>Fim (23:59:59.9999999) do último dia do mês.</summary>
    public static DateTime EndOfMonth(this DateTime value) =>
        new DateTime(value.Year, value.Month, DateTime.DaysInMonth(value.Year, value.Month), 0, 0, 0, value.Kind).EndOfDay();

    /// <summary>Início (00:00) de 1º de janeiro.</summary>
    public static DateTime StartOfYear(this DateTime value) => new(value.Year, 1, 1, 0, 0, 0, value.Kind);

    /// <summary>Fim (23:59:59.9999999) de 31 de dezembro.</summary>
    public static DateTime EndOfYear(this DateTime value) => new DateTime(value.Year, 12, 31, 0, 0, 0, value.Kind).EndOfDay();

    /// <summary>Indica se é sábado ou domingo.</summary>
    public static bool IsWeekend(this DateTime value) => value.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;

    /// <summary>Indica se é de segunda a sexta.</summary>
    public static bool IsWeekday(this DateTime value) => !value.IsWeekend();

    /// <summary>Indica se é dia útil: de segunda a sexta e fora de <paramref name="holidays"/>.</summary>
    public static bool IsBusinessDay(this DateTime value, IReadOnlySet<DateOnly>? holidays = null) =>
        DateOnly.FromDateTime(value).IsBusinessDay(holidays);

    /// <summary>Soma (ou subtrai) dias úteis, preservando o horário.</summary>
    public static DateTime AddBusinessDays(this DateTime value, int days, IReadOnlySet<DateOnly>? holidays = null) =>
        DateOnly.FromDateTime(value).AddBusinessDays(days, holidays).ToDateTime(TimeOnly.FromDateTime(value), value.Kind);

    /// <summary>Conta os dias úteis depois de <paramref name="start"/> até <paramref name="end"/> (inclusive), ignorando o horário.</summary>
    public static int CountBusinessDaysUntil(this DateTime start, DateTime end, IReadOnlySet<DateOnly>? holidays = null) =>
        DateOnly.FromDateTime(start).CountBusinessDaysUntil(DateOnly.FromDateTime(end), holidays);

    /// <summary>Idade em anos completos em <paramref name="on"/> (padrão: hoje).</summary>
    public static int Age(this DateTime birthDate, DateTime? on = null) =>
        DateOnly.FromDateTime(birthDate).Age(DateOnly.FromDateTime(on ?? DateTime.Today));

    /// <summary>Parte de data.</summary>
    public static DateOnly ToDateOnly(this DateTime value) => DateOnly.FromDateTime(value);

    /// <summary>Parte de horário.</summary>
    public static TimeOnly ToTimeOnly(this DateTime value) => TimeOnly.FromDateTime(value);

    /// <summary>
    /// Trunca para a precisão informada. Ex.: <c>now.TruncateTo(TimeSpan.FromSeconds(1))</c> remove os milissegundos
    /// (útil para comparar com valores vindos do banco).
    /// </summary>
    public static DateTime TruncateTo(this DateTime value, TimeSpan precision)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(precision, TimeSpan.Zero);
        return new DateTime(value.Ticks - (value.Ticks % precision.Ticks), value.Kind);
    }

    /// <inheritdoc cref="TruncateTo(DateTime, TimeSpan)"/>
    public static DateTimeOffset TruncateTo(this DateTimeOffset value, TimeSpan precision)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(precision, TimeSpan.Zero);
        return new DateTimeOffset(value.Ticks - (value.Ticks % precision.Ticks), value.Offset);
    }

    /// <summary>Formato ISO 8601 round-trip (<c>"O"</c>). Ex.: <c>2026-12-01T10:30:00.0000000Z</c>.</summary>
    public static string ToIso8601(this DateTime value) => value.ToString("O", CultureInfo.InvariantCulture);

    /// <inheritdoc cref="ToIso8601(DateTime)"/>
    public static string ToIso8601(this DateTimeOffset value) => value.ToString("O", CultureInfo.InvariantCulture);

    /// <summary>Segundos desde 1970-01-01 UTC. Datas com <see cref="DateTimeKind.Unspecified"/> são tratadas como UTC.</summary>
    public static long ToUnixTimeSeconds(this DateTime value) => new DateTimeOffset(AsUtc(value)).ToUnixTimeSeconds();

    /// <summary>Milissegundos desde 1970-01-01 UTC. Datas com <see cref="DateTimeKind.Unspecified"/> são tratadas como UTC.</summary>
    public static long ToUnixTimeMilliseconds(this DateTime value) => new DateTimeOffset(AsUtc(value)).ToUnixTimeMilliseconds();

    /// <summary>
    /// Converte para o fuso informado (IANA ou Windows). Datas com <see cref="DateTimeKind.Unspecified"/> são tratadas como UTC.
    /// Ex.: <c>DateTime.UtcNow.ToTimeZone("America/Sao_Paulo")</c>.
    /// </summary>
    public static DateTime ToTimeZone(this DateTime value, string timeZoneId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(timeZoneId);
        return TimeZoneInfo.ConvertTimeFromUtc(AsUtc(value), TimeZoneInfo.FindSystemTimeZoneById(timeZoneId));
    }

    /// <summary>Converte para o fuso informado (IANA ou Windows), ajustando o offset.</summary>
    public static DateTimeOffset ToTimeZone(this DateTimeOffset value, string timeZoneId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(timeZoneId);
        return TimeZoneInfo.ConvertTimeBySystemTimeZoneId(value, timeZoneId);
    }

    private static DateTime AsUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc),
    };
}
