using FsCheck.Xunit;

namespace FxLab.Domain.Tests;

public class MoneyPropertyTests
{
    private static readonly Currency[] Currencies =
    {
        new Currency("USD"), new Currency("EUR"), new Currency("GBP"), new Currency("JPY")
    };

    // ---- helpers: FsCheck generates plain numbers, we turn them into Money ----

    private static Money Make(int cents, Currency currency) => new(cents / 100m, currency);

    private static Money Usd(int cents) => Make(cents, new Currency("USD"));

    private static Currency PickCurrency(byte index) => Currencies[index % Currencies.Length];

    // Always returns two DIFFERENT currencies, and every ordered pair is reachable.
    private static (Currency First, Currency Second) DifferentCurrencies(byte first, byte offset)
    {
        var i = first % Currencies.Length;
        var step = 1 + offset % (Currencies.Length - 1);   // 1 .. Length-1, never a full lap
        return (Currencies[i], Currencies[(i + step) % Currencies.Length]);
    }

    private static bool ThrowsInvalidOperation(Func<Money> action)
    {
        try
        {
            action();
            return false;
        }
        catch (InvalidOperationException)
        {
            return true;
        }
    }

    // ---- addition and subtraction ----

    [Property]
    public bool Addition_IsCommutative(int a, int b) =>
        Usd(a) + Usd(b) == Usd(b) + Usd(a);

    [Property]
    public bool Addition_IsAssociative(int a, int b, int c) =>
        (Usd(a) + Usd(b)) + Usd(c) == Usd(a) + (Usd(b) + Usd(c));

    [Property]
    public bool Addition_OfZero_IsIdentity(int a) =>
        Usd(a) + Usd(0) == Usd(a);

    [Property]
    public bool Subtraction_OfSelf_IsZero(int a) =>
        Usd(a) - Usd(a) == Usd(0);

    [Property]
    public bool AddThenSubtract_RoundTrips(int a, int b) =>
        (Usd(a) + Usd(b)) - Usd(b) == Usd(a);

    // ---- multiplication ----

    [Property]
    public bool Multiplication_ByOne_IsIdentity(int a) =>
        Usd(a) * 1m == Usd(a);

    [Property]
    public bool Multiplication_DistributesOverAddition(int a, int b, int k) =>
        (Usd(a) + Usd(b)) * k == Usd(a) * k + Usd(b) * k;

    [Property]
    public bool Multiplication_GivesSameResultWithFactorOnEitherSide(int a, int k) =>
        Usd(a) * k == k * Usd(a);

    // ---- currencies ----

    [Property]
    public bool DifferentCurrencies_AlwaysThrow(byte first, byte offset, int a, int b)
    {
        var (x, y) = DifferentCurrencies(first, offset);

        return ThrowsInvalidOperation(() => Make(a, x) + Make(b, y))
            && ThrowsInvalidOperation(() => Make(a, x) - Make(b, y));
    }

    [Property]
    public bool SameCurrency_IsPreservedByArithmetic(byte c, int a, int b)
    {
        var currency = PickCurrency(c);
        var left = Make(a, currency);
        var right = Make(b, currency);

        return (left + right).Currency == currency
            && (left - right).Currency == currency
            && (left * 2m).Currency == currency;
    }

    // ---- equality ----

    [Property]
    public bool EqualAmounts_WithDifferentScale_HaveEqualHashCodes(int a, byte c)
    {
        var currency = PickCurrency(c);
        var plain = new Money(a, currency);
        var withTrailingZeros = new Money(a + 0.00m, currency);

        return plain == withTrailingZeros
            && plain.GetHashCode() == withTrailingZeros.GetHashCode();
    }

    // ---- why decimal: one ordinary example, not a property ----

    [Fact]
    public void Decimal_AddsExactly_WhereDoubleDoesNot()
    {
        double x = 0.1, y = 0.2;

        Assert.NotEqual(0.3, x + y);          // binary floating point: 0.30000000000000004
        Assert.Equal(0.3m, 0.1m + 0.2m);      // decimal: exactly 0.3
    }
}