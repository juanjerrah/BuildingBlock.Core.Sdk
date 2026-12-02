using BuildingBlocks.Core.Extensions;

namespace BuildingBlocks.Core.Tests;

public sealed class DocumentExtensionsTests
{
    [Theory]
    [InlineData("529.982.247-25", true)]
    [InlineData("52998224725", true)]
    [InlineData("529 982 247 25", true)]
    [InlineData("529.982.247-24", false)]
    [InlineData("111.111.111-11", false)]
    [InlineData("5299822472", false)]
    [InlineData("529982247250", false)]
    [InlineData("52998224725a", false)]
    [InlineData(null, false)]
    public void IsValidCpf(string? input, bool expected) => Assert.Equal(expected, input.IsValidCpf());

    [Theory]
    [InlineData("11.222.333/0001-81", true)]
    [InlineData("11222333000181", true)]
    [InlineData("11.222.333/0001-82", false)]
    [InlineData("00.000.000/0000-00", false)]
    [InlineData("12.ABC.345/01DE-35", true)]   // CNPJ alfanumérico (exemplo oficial da Receita Federal)
    [InlineData("12.abc.345/01de-35", true)]
    [InlineData("12.ABC.345/01DE-36", false)]
    [InlineData("12.ABC.345/01DE-3A", false)]  // dígitos verificadores são sempre numéricos
    [InlineData("12.ABC.345/01D!-35", false)]
    public void IsValidCnpj(string? input, bool expected) => Assert.Equal(expected, input.IsValidCnpj());

    [Fact]
    public void Normalize_retorna_valor_para_persistir_ou_null()
    {
        Assert.Equal("52998224725", "529.982.247-25".NormalizeCpf());
        Assert.Equal("12ABC34501DE35", "12.abc.345/01de-35".NormalizeCnpj());
        Assert.Null("123".NormalizeCpf());
    }

    [Fact]
    public void Format_aplica_mascara_ou_retorna_original()
    {
        Assert.Equal("529.982.247-25", "52998224725".FormatCpf());
        Assert.Equal("11.222.333/0001-81", "11222333000181".FormatCnpj());
        Assert.Equal("12.ABC.345/01DE-35", "12abc34501de35".FormatCnpj());
        Assert.Equal("123", "123".FormatCpf());
    }
}
