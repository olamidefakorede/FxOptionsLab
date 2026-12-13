using System.Reflection;

namespace FxLab.Domain.Tests;

// Pins down acceptance criteria that had no explicit test.
public class DomainAcceptanceTests
{
    [Fact]
    public void FR1_AC2_EqualCurrencyPairs_HaveEqualHashCodes()
    {
        var upper = CurrencyPair.Parse("EURUSD");
        var lower = CurrencyPair.Parse("eurusd");

        Assert.Equal(upper, lower);
        Assert.Equal(upper.GetHashCode(), lower.GetHashCode());
    }

    [Fact]
    public void FR2_AC3_Money_IsAnImmutableValueType()
    {
        var type = typeof(Money);

        Assert.True(type.IsValueType);

        var fields = type.GetFields(
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        Assert.All(fields, field => Assert.True(field.IsInitOnly, $"{field.Name} is not readonly"));
    }

    [Fact]
    public void FR3_AC1_VanillaOption_HasNoPublicSetters()
    {
        var settable = typeof(VanillaOption)
            .GetProperties()
            .Where(property => property.SetMethod is not null)
            .Select(property => property.Name);

        Assert.Empty(settable);
    }
}