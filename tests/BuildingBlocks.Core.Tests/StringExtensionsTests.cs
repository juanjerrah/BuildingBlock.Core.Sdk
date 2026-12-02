using System.Globalization;
using BuildingBlocks.Core.Extensions;

namespace BuildingBlocks.Core.Tests;

public sealed class StringExtensionsTests
{
    private enum Status { Active = 1, Inactive = 2 }

    [Theory]
    [InlineData("Ação é Pública, coração!", "Acao e Publica, coracao!")]
    [InlineData("Ñandú über", "Nandu uber")]
    public void RemoveDiacritics_remove_acentos(string input, string expected) =>
        Assert.Equal(expected, input.RemoveDiacritics());

    [Theory]
    [InlineData("Café com Leite & Pão!", "cafe-com-leite-pao")]
    [InlineData("  --Olá   Mundo--  ", "ola-mundo")]
    [InlineData("Produto 2026 (Novo)", "produto-2026-novo")]
    public void ToSlug_gera_slug(string input, string expected) => Assert.Equal(expected, input.ToSlug());

    [Theory]
    [InlineData("order_id", "orderId", "OrderId", "order_id", "order-id")]
    [InlineData("OrderId", "orderId", "OrderId", "order_id", "order-id")]
    [InlineData("HTTPServerError", "httpServerError", "HttpServerError", "http_server_error", "http-server-error")]
    [InlineData("customer first-name", "customerFirstName", "CustomerFirstName", "customer_first_name", "customer-first-name")]
    [InlineData("version2Api", "version2Api", "Version2Api", "version2_api", "version2-api")]
    public void Conversoes_de_caixa(string input, string camel, string pascal, string snake, string kebab)
    {
        Assert.Equal(camel, input.ToCamelCase());
        Assert.Equal(pascal, input.ToPascalCase());
        Assert.Equal(snake, input.ToSnakeCase());
        Assert.Equal(kebab, input.ToKebabCase());
    }

    [Fact]
    public void ToTitleCase_respeita_cultura() =>
        Assert.Equal("João Da Silva", "JOÃO DA SILVA".ToTitleCase(new CultureInfo("pt-BR")));

    [Theory]
    [InlineData("Building blocks", 10, "...", "Buildin...")]
    [InlineData("curto", 10, "...", "curto")]
    [InlineData("abcdef", 3, "", "abc")]
    public void Truncate_limita_tamanho_incluindo_sufixo(string input, int max, string suffix, string expected) =>
        Assert.Equal(expected, input.Truncate(max, suffix));

    [Fact]
    public void Truncate_nao_quebra_surrogate_pairs() => Assert.Equal("ab", "ab😀cd".Truncate(3));

    [Theory]
    [InlineData("4111111111111111", 0, 4, "************1111")]
    [InlineData("12345678900", 3, 2, "123******00")]
    [InlineData("abc", 2, 2, "***")]
    public void Mask_mascara_o_meio(string input, int start, int end, string expected) =>
        Assert.Equal(expected, input.Mask(start, end));

    [Theory]
    [InlineData("joao.silva@empresa.com", "j***@empresa.com")]
    [InlineData("invalido", "********")]
    public void MaskEmail_mascara_parte_local(string input, string expected) => Assert.Equal(expected, input.MaskEmail());

    [Theory]
    [InlineData("joao@empresa.com.br", true)]
    [InlineData("joao+tag@sub.empresa.io", true)]
    [InlineData("joao@empresa", false)]
    [InlineData("joao @empresa.com", false)]
    [InlineData("joao@@empresa.com", false)]
    [InlineData("joao@empresa..com", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsValidEmail(string? input, bool expected) => Assert.Equal(expected, input.IsValidEmail());

    [Fact]
    public void OnlyDigits_mantem_apenas_digitos() => Assert.Equal("11987654321", "(11) 98765-4321".OnlyDigits());

    [Fact]
    public void Parse_usa_cultura_invariante_e_nao_lanca()
    {
        Assert.Equal(10.5m, "10.5".ParseOrNull<decimal>());
        Assert.Null("abc".ParseOrNull<int>());
        Assert.Equal(7, "abc".ParseOrDefault(7));
        Assert.Equal(10.5m, "10,5".ParseOrDefault<decimal>(provider: new CultureInfo("pt-BR")));
        Assert.Equal(Guid.Empty, "x".ParseOrDefault<Guid>());
    }

    [Fact]
    public void ToEnum_aceita_nome_e_numero_definidos()
    {
        Assert.Equal(Status.Active, "active".ToEnum<Status>());
        Assert.Equal(Status.Inactive, "2".ToEnumOrNull<Status>());
        Assert.Null("42".ToEnumOrNull<Status>());
        Assert.Throws<ArgumentException>(() => "outro".ToEnum<Status>());
    }

    [Fact]
    public void Helpers_de_nulo_e_comparacao()
    {
        string? empty = "   ";

        Assert.False(empty.HasValue());
        Assert.Null(empty.TrimToNull());
        Assert.Equal("x", " x ".TrimToNull());
        Assert.True("ABC".EqualsIgnoreCase("abc"));
        Assert.True("Building Blocks".ContainsIgnoreCase("BLOCKS"));
        Assert.Equal("Olá", "Olá".ToBase64().FromBase64());
    }
}
