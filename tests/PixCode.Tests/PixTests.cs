using Xunit;

namespace PixCode.Tests;

public class PixTests
{
    // Example from Banco Central's BR Code manual.
    private const string Official =
        "00020126580014br.gov.bcb.pix0136123e4567-e12b-12d1-a456-4266554400005204000053039865802BR" +
        "5913Fulano de Tal6008BRASILIA62070503***63041D3D";

    private static PixPayload Sample => new()
    {
        Key = "123e4567-e12b-12d1-a456-426655440000", MerchantName = "Fulano de Tal", MerchantCity = "BRASILIA",
    };

    [Fact]
    public void Matches_the_official_example() => Assert.Equal(Official, Sample.ToString());

    [Fact]
    public void Crc_matches_the_standard_check_value() => Assert.Equal("29B1", Crc16.Compute("123456789"));

    [Fact]
    public void What_is_written_can_be_read()
    {
        var read = PixPayload.Parse((Sample with { Amount = 1234.5m, TxId = "ORDER42", Description = "Coffee" }).ToString());
        Assert.Equal(1234.5m, read.Amount);
        Assert.Equal("ORDER42", read.TxId);
        Assert.Equal("Coffee", read.Description);
    }

    [Theory]
    [InlineData("529.982.247-25", "52998224725")]
    [InlineData("11.222.333/0001-81", "11222333000181")]
    [InlineData("Me@Example.com", "me@example.com")]
    [InlineData("(35) 99999-0000", "+5535999990000")]
    [InlineData("+55 35 99999-0000", "+5535999990000")]
    public void Accepts_keys_as_people_type_them(string typed, string expected) =>
        Assert.Equal(expected, PixKey.Normalize(typed));

    [Theory]
    [InlineData("")]
    [InlineData("111.111.111-11")]
    [InlineData("11.222.333/0001-82")]
    [InlineData("me@nowhere")]
    [InlineData("abc")]
    public void Refuses_invalid_keys(string key) => Assert.Throws<ArgumentException>(() => PixKey.Normalize(key));

    [Fact]
    public void Removes_accents_and_cuts_long_names()
    {
        var text = (Sample with { MerchantName = "Panificação São João do Itajubá Ltda", MerchantCity = "Itajubá" }).ToString();
        Assert.Contains("5925Panificacao Sao Joao do I", text);
        Assert.Contains("6007Itajuba", text);
    }

    [Fact]
    public void A_long_description_never_breaks_the_code()
    {
        var text = (Sample with { Description = new string('x', 200) }).ToString();
        // 99 characters shared by the domain (18), the key (40) and this field's own header (4).
        Assert.Equal(37, PixPayload.Parse(text).Description!.Length);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(1.999)]
    public void Refuses_invalid_amounts(double amount) =>
        Assert.Throws<ArgumentException>(() => (Sample with { Amount = (decimal)amount }).ToString());

    [Fact]
    public void Detects_one_changed_character() =>
        Assert.Throws<FormatException>(() => PixPayload.Parse(Official.Replace("Fulano", "Fulana")));

    [Theory]
    [InlineData("")]
    [InlineData("hello")]
    [InlineData("00020163041234")]
    public void Refuses_text_that_is_not_pix(string text) =>
        Assert.Throws<FormatException>(() => PixPayload.Parse(text));
}
