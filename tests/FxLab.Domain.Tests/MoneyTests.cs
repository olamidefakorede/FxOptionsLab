namespace FxLab.Domain.Tests;

public class MoneyTests
{
    private static readonly Currency Usd = new("USD");
    private static readonly Currency Eur = new("EUR");

    [Fact]
    public void Add_SameCurrency_SumsAmounts()
    {
        var result = new Money(10.50m, Usd) + new Money(2.25m, Usd);

        Assert.Equal(new Money(12.75m, Usd), result);
    }

    [Fact]
    public void Subtract_SameCurrency_SubtractsAmounts()
    {
        var result = new Money(10m, Usd) - new Money(2.50m, Usd);

        Assert.Equal(new Money(7.50m, Usd), result);
    }

    [Fact]
    public void Add_DifferentCurrencies_Throws()
    {
        Assert.Throws<InvalidOperationException>(
            () => new Money(1m, Usd) + new Money(1m, Eur));
    }

    [Fact]
    public void Subtract_DifferentCurrencies_Throws()
    {
        Assert.Throws<InvalidOperationException>(
            () => new Money(1m, Usd) - new Money(1m, Eur));
    }

    [Fact]
    public void Multiply_ByDecimal_ScalesAmount()
    {
        var result = new Money(100m, Usd) * 1.5m;

        Assert.Equal(new Money(150m, Usd), result);
    }

    [Fact]
    public void Multiply_DecimalOnTheLeft_GivesSameResult()
    {
        var result = 1.5m * new Money(100m, Usd);

        Assert.Equal(new Money(150m, Usd), result);
    }

    [Fact]
    public void Equality_SameAmountAndCurrency_AreEqual()
    {
        Assert.Equal(new Money(5m, Usd), new Money(5m, Usd));
    }

    [Fact]
    public void Equality_TrailingZerosDoNotMatter()
    {
        Assert.Equal(new Money(10m, Usd), new Money(10.00m, Usd));
    }

    [Fact]
    public void Equality_SameAmountDifferentCurrency_AreNotEqual()
    {
        Assert.NotEqual(new Money(5m, Usd), new Money(5m, Eur));
    }
}