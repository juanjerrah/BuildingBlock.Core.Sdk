using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using BuildingBlocks.Core.Extensions;
using BuildingBlocks.Core.Pagination;

namespace BuildingBlocks.Core.Tests;

public sealed class MiscExtensionsTests
{
    private enum OrderStatus
    {
        [Description("Aguardando pagamento")] Pending,
        [Display(Name = "Pago")] Paid,
        Cancelled,
    }

    [Fact]
    public void Numericos()
    {
        Assert.Equal(2.35m, 2.345m.RoundTo());
        Assert.Equal(12.5m, 25m.PercentageOf(200));
        Assert.Equal(0m, 25m.PercentageOf(0));
        Assert.Equal(20m, 200m.ApplyPercentage(10));
        Assert.Equal("R$ 1.234,50", 1234.5m.ToCurrency(new CultureInfo("pt-BR")).Replace(' ', ' '));
        Assert.True(5.IsPositive() && (-1.5).IsNegative() && 0m.IsZero() && 4.IsEven() && 3L.IsOdd());
        Assert.Equal("1.5 KB", 1536L.ToFileSize(provider: CultureInfo.InvariantCulture));
        Assert.Equal("0 B", 0L.ToFileSize(provider: CultureInfo.InvariantCulture));
        Assert.Equal("2 GB", (2L * 1024 * 1024 * 1024).ToFileSize(provider: CultureInfo.InvariantCulture));
        Assert.Equal(10, 15.Clamp(0, 10));
        Assert.True(5.IsBetween(1, 5) && !5.IsBetween(1, 5, inclusive: false));
    }

    [Fact]
    public void Colecoes()
    {
        int[]? none = null;
        string?[] names = ["a", null, "b"];
        int?[] numbers = [1, null, 3];

        Assert.True(none.IsNullOrEmpty());
        Assert.False(new[] { 1 }.IsNullOrEmpty());
        Assert.Empty(none.EmptyIfNull());
        Assert.Equal(["a", "b"], names.WhereNotNull());
        Assert.Equal([1, 3], numbers.WhereNotNull());
        Assert.Equal([2, 4], new[] { 1, 2, 3, 4 }.WhereIf(true, n => n % 2 == 0));
        Assert.Equal([1, 2], new[] { 1, 2 }.WhereIf(false, n => n > 5));
        Assert.Equal("1, 2, 3", new[] { 1, 2, 3 }.JoinToString());
    }

    [Fact]
    public void Paginacao_em_IQueryable_e_PageRequest_normalizado()
    {
        var query = Enumerable.Range(1, 30).AsQueryable();
        var request = new PageRequest { Page = 0, PageSize = 1000 };

        var page = query.WhereIf(true, n => n > 10).ToPagedResult(new PageRequest { Page = 2, PageSize = 15 });

        Assert.Equal((1, PageRequest.MaxPageSize), (request.Page, request.PageSize));
        Assert.Equal([26, 27, 28, 29, 30], page.Items);
        Assert.Equal((20, 2, false), (page.TotalCount, page.TotalPages, page.HasNextPage));
        Assert.Equal(["26"], page.Map(n => n.ToString(CultureInfo.InvariantCulture)).Items.Take(1));
    }

    [Fact]
    public void Enum_e_Guid()
    {
        Assert.Equal("Aguardando pagamento", OrderStatus.Pending.GetDescription());
        Assert.Equal("Pago", OrderStatus.Paid.GetDescription());
        Assert.Equal("Cancelled", OrderStatus.Cancelled.GetDescription());
        Assert.True(Guid.Empty.IsEmpty());
        Assert.True(((Guid?)null).IsNullOrEmpty());
    }
}
