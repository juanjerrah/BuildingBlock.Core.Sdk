namespace BuildingBlocks.Core.Extensions;

/// <summary>Extensions para <see cref="DateOnly"/>.</summary>
/// <remarks>
/// Os métodos de dias úteis consideram sábado e domingo como não úteis e aceitam um conjunto opcional de feriados.
/// </remarks>
public static class DateOnlyExtensions
{
    /// <summary>Primeiro dia da semana que contém a data (padrão: segunda-feira).</summary>
    public static DateOnly StartOfWeek(this DateOnly date, DayOfWeek firstDayOfWeek = DayOfWeek.Monday) =>
        date.AddDays(-((7 + (date.DayOfWeek - firstDayOfWeek)) % 7));

    /// <summary>Último dia da semana que contém a data (padrão: semana de segunda a domingo).</summary>
    public static DateOnly EndOfWeek(this DateOnly date, DayOfWeek firstDayOfWeek = DayOfWeek.Monday) =>
        date.StartOfWeek(firstDayOfWeek).AddDays(6);

    /// <summary>Primeiro dia do mês.</summary>
    public static DateOnly StartOfMonth(this DateOnly date) => new(date.Year, date.Month, 1);

    /// <summary>Último dia do mês.</summary>
    public static DateOnly EndOfMonth(this DateOnly date) =>
        new(date.Year, date.Month, DateTime.DaysInMonth(date.Year, date.Month));

    /// <summary>Primeiro dia do ano.</summary>
    public static DateOnly StartOfYear(this DateOnly date) => new(date.Year, 1, 1);

    /// <summary>Último dia do ano.</summary>
    public static DateOnly EndOfYear(this DateOnly date) => new(date.Year, 12, 31);

    /// <summary>Indica se é sábado ou domingo.</summary>
    public static bool IsWeekend(this DateOnly date) => date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;

    /// <summary>Indica se é de segunda a sexta.</summary>
    public static bool IsWeekday(this DateOnly date) => !date.IsWeekend();

    /// <summary>Indica se é dia útil: de segunda a sexta e fora de <paramref name="holidays"/>.</summary>
    public static bool IsBusinessDay(this DateOnly date, IReadOnlySet<DateOnly>? holidays = null) =>
        !date.IsWeekend() && holidays?.Contains(date) != true;

    /// <summary>
    /// Soma (ou subtrai, se negativo) dias úteis. Ex.: sexta-feira + 1 dia útil = segunda-feira.
    /// </summary>
    public static DateOnly AddBusinessDays(this DateOnly date, int days, IReadOnlySet<DateOnly>? holidays = null)
    {
        var step = Math.Sign(days);
        var remaining = Math.Abs(days);
        while (remaining > 0)
        {
            date = date.AddDays(step);
            if (date.IsBusinessDay(holidays))
            {
                remaining--;
            }
        }

        return date;
    }

    /// <summary>
    /// Conta os dias úteis depois de <paramref name="start"/> até <paramref name="end"/> (inclusive).
    /// É o inverso de <see cref="AddBusinessDays"/>; negativo se <paramref name="end"/> for anterior.
    /// </summary>
    public static int CountBusinessDaysUntil(this DateOnly start, DateOnly end, IReadOnlySet<DateOnly>? holidays = null)
    {
        if (end < start)
        {
            return -end.CountBusinessDaysUntil(start, holidays);
        }

        var count = 0;
        for (var day = start.AddDays(1); day <= end; day = day.AddDays(1))
        {
            if (day.IsBusinessDay(holidays))
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>
    /// Idade em anos completos em <paramref name="on"/> (padrão: hoje). Nascidos em 29/02 completam ano em 01/03 nos anos não bissextos (Código Civil, art. 132, §3º).
    /// </summary>
    public static int Age(this DateOnly birthDate, DateOnly? on = null)
    {
        var reference = on ?? DateOnly.FromDateTime(DateTime.Today);
        var age = reference.Year - birthDate.Year;
        if (birthDate > reference.AddYears(-age))
        {
            age--;
        }

        return age;
    }
}
