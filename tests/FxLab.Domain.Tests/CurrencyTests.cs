namespace FxLab.Domain.Tests;

public class CurrencyTests
{
    [Fact]
    public void Create_WithValidCode_ReturnsCurrencyWithThatCode()
    {
        // Arrange
        var code = "USD";

        // Act
        var currency = new Currency(code);

        // Assert
        Assert.Equal("USD", currency.Code);
    }

    [Fact]
    public void Create_WithLowercaseCode_NormalisesToUppercase()
    {
        var currency = new Currency("usd");

        Assert.Equal("USD", currency.Code);
    }

    [Theory]
    [InlineData("XXX")]
    [InlineData("US")]
    [InlineData("")]
    [InlineData("  ")]
    public void Create_WithUnsupportedCode_ThrowsArgumentException(string code)
    {
        Assert.Throws<ArgumentException>(() => new Currency(code));
    }

    [Fact]
    public void Create_WithNullCode_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new Currency(null!));
    }

    [Fact]
    public void Equality_SameCode_AreEqual()
    {
        Assert.Equal(new Currency("EUR"), new Currency("EUR"));
    }

    [Theory]
    [InlineData("USD", true)]
    [InlineData("usd", true)]
    [InlineData("XXX", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void TryParse_ReturnsWhetherCodeIsSupported(string? code, bool expected)
    {
        var result = Currency.TryParse(code, out var currency);

        Assert.Equal(expected, result);
        if (expected)
        {
            Assert.Equal("USD", currency.Code);
        }
    }
}