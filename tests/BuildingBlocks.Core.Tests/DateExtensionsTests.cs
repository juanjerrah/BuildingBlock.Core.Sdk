using BuildingBlocks.Core.Extensions;

namespace BuildingBlocks.Core.Tests;

public sealed class DateExtensionsTests
{
    private static readonly DateTime Wednesday = new(2026, 12, 2, 15, 30, 45, DateTimeKind.Utc);

    [Fact]
    public void Inicio_e_fim_de_periodos_preservam_Kind()
    {
        Assert.Equal(new DateTime(2026, 12, 2, 0, 0, 0, DateTimeKind.Utc), Wednesday.StartOfDay());
        Assert.Equal(new DateTime(2026, 12, 2, 0, 0, 0, DateTimeKind.Utc).AddDays(1).AddTicks(-1), Wednesday.EndOfDay());
        Assert.Equal(new DateTime(2026, 11, 30), Wednesday.StartOfWeek());
        Assert.Equal(new DateTime(2026, 11, 29), Wednesday.StartOfWeek(DayOfWeek.Sunday));
        Assert.Equal(new DateTime(2026, 12, 1), Wednesday.StartOfMonth());
        Assert.Equal(new DateOnly(2028, 2, 29), new DateOnly(2028, 2, 10).EndOfMonth());
        Assert.Equal(DateTimeKind.Utc, Wednesday.EndOfMonth().Kind);
        Assert.Equal(new DateTime(2026, 12, 31, 23, 59, 59).AddTicks(9_999_999), Wednesday.EndOfYear());
    }

    [Fact]
    public void Dias_uteis_pulam_fim_de_semana_e_feriados()
    {
        var friday = new DateOnly(2026, 12, 18);
        var holidays = new HashSet<DateOnly> { new(2026, 12, 25) };

        Assert.Equal(new DateOnly(2026, 12, 21), friday.AddBusinessDays(1));
        Assert.Equal(new DateOnly(2026, 12, 28), friday.AddBusinessDays(5, holidays));
        Assert.Equal(new DateOnly(2026, 12, 17), new DateOnly(2026, 12, 21).AddBusinessDays(-2));
        Assert.Equal(5, friday.CountBusinessDaysUntil(new DateOnly(2026, 12, 28), holidays));
        Assert.Equal(-1, new DateOnly(2026, 12, 21).CountBusinessDaysUntil(friday));
        Assert.False(new DateOnly(2026, 12, 25).IsBusinessDay(holidays));
    }

    [Fact]
    public void AddBusinessDays_em_DateTime_preserva_horario() =>
        Assert.Equal(new DateTime(2026, 12, 7, 15, 30, 45, DateTimeKind.Utc), Wednesday.AddBusinessDays(3));

    [Theory]
    [InlineData("1990-12-02", "2026-12-02", 36)]
    [InlineData("1990-12-03", "2026-12-02", 35)]
    [InlineData("2000-02-29", "2026-02-28", 25)]
    [InlineData("2000-02-29", "2026-03-01", 26)]
    [InlineData("2000-02-29", "2028-02-29", 28)]
    public void Age_considera_aniversario(string birth, string on, int expected) =>
        Assert.Equal(expected, DateOnly.Parse(birth, System.Globalization.CultureInfo.InvariantCulture)
            .Age(DateOnly.Parse(on, System.Globalization.CultureInfo.InvariantCulture)));

    [Fact]
    public void Conversoes_de_formato_e_fuso()
    {
        var unspecified = new DateTime(2026, 12, 2, 12, 0, 0, DateTimeKind.Unspecified);

        Assert.Equal(new DateTime(2026, 12, 2, 9, 0, 0), unspecified.ToTimeZone("America/Sao_Paulo"));
        Assert.Equal(1796212800, unspecified.ToUnixTimeSeconds());
        Assert.Equal("2026-12-02T15:30:45.0000000Z", Wednesday.ToIso8601());
        Assert.Equal(new DateTime(2026, 12, 2, 15, 30, 0, DateTimeKind.Utc), Wednesday.TruncateTo(TimeSpan.FromMinutes(1)));
        Assert.True(Wednesday.IsBetween(Wednesday.StartOfDay(), Wednesday.EndOfDay()));
    }
}
