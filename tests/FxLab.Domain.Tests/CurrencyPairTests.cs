namespace FxLab.Domain.Tests;

public class CurrencyPairTests
{
    [Fact]
    public void Parse_WithValidCode_SplitsIntoBaseAndQuote()
    {
        var pair = CurrencyPair.Parse("EURUSD");

        Assert.Equal(new Currency("EUR"), pair.Base);
        Assert.Equal(new Currency("USD"), pair.Quote);
    }

    [Fact]
    public void Parse_IsCaseInsensitive()
    {
        Assert.Equal(CurrencyPair.Parse("EURUSD"), CurrencyPair.Parse("eurusd"));
    }

    [Fact]
    public void Equality_ReversedPair_IsNotEqual()
    {
        Assert.NotEqual(CurrencyPair.Parse("EURUSD"), CurrencyPair.Parse("USDEUR"));
    }

    [Fact]
    public void ToString_ReturnsConcatenatedCodes()
    {
        Assert.Equal("GBPUSD", CurrencyPair.Parse("GBPUSD").ToString());
    }

    [Theory]
    [InlineData("EURUS")]    // too short
    [InlineData("EURUSDX")]  // too long
    [InlineData("")]
    [InlineData("EURXXX")]   // unsupported quote currency
    [InlineData("USDUSD")]   // same currency on both sides
    public void TryParse_WithInvalidInput_ReturnsFalse(string text)
    {
        Assert.False(CurrencyPair.TryParse(text, out _));
    }

    [Theory]
    [InlineData("EURUS")]
    [InlineData("EURXXX")]
    [InlineData("USDUSD")]
    public void Parse_WithInvalidInput_ThrowsFormatException(string text)
    {
        Assert.Throws<FormatException>(() => CurrencyPair.Parse(text));
    }
}