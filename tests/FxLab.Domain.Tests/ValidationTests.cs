using System.Reflection;

namespace FxLab.Domain.Tests;

public class ValidationTests
{
    // Small throwaway types the validator can inspect.
    private sealed class Sample
    {
        [Positive] public decimal Strike { get; init; } = 1m;
        [Positive] public int Count { get; init; } = 1;
        public decimal Unmarked { get; init; }
    }

    private sealed class CustomMessageSample
    {
        [Positive(Message = "Notional must be positive.")]
        public decimal Notional { get; init; }
    }

    private sealed class UnsupportedSample
    {
        [Positive]
        public string Name { get; init; } = "x";
    }

    // ---- the attribute itself ----

    [Theory]
    [InlineData(1, true)]
    [InlineData(0, false)]
    [InlineData(-1, false)]
    public void IsValid_Int_RequiresGreaterThanZero(int value, bool expected) =>
        Assert.Equal(expected, new PositiveAttribute().IsValid(value));

    [Theory]
    [InlineData(0.01, true)]
    [InlineData(0.0, false)]
    [InlineData(-0.01, false)]
    public void IsValid_Decimal_RequiresGreaterThanZero(double value, bool expected) =>
        Assert.Equal(expected, new PositiveAttribute().IsValid((decimal)value));

    [Theory]
    [InlineData(long.MaxValue, true)]
    [InlineData(0L, false)]
    [InlineData(long.MinValue, false)]
    public void IsValid_Long_RequiresGreaterThanZero(long value, bool expected) =>
        Assert.Equal(expected, new PositiveAttribute().IsValid(value));

    [Fact]
    public void IsValid_Null_ReturnsFalse() =>
        Assert.False(new PositiveAttribute().IsValid(null));

    [Fact]
    public void IsValid_UnsupportedType_Throws() =>
        Assert.Throws<NotSupportedException>(() => new PositiveAttribute().IsValid("abc"));

    [Fact]
    public void Attribute_CanOnlyBeAppliedToProperties()
    {
        var usage = typeof(PositiveAttribute).GetCustomAttribute<AttributeUsageAttribute>()
            ?? throw new InvalidOperationException("PositiveAttribute has no AttributeUsage.");

        Assert.Equal(AttributeTargets.Property, usage.ValidOn);
        Assert.False(usage.AllowMultiple);
    }

    // ---- the validator ----

    [Fact]
    public void Validate_WhenEverythingIsValid_ReturnsNoErrors()
    {
        var errors = AttributeValidator.Validate(new Sample());

        Assert.Empty(errors);
    }

    [Fact]
    public void Validate_OneInvalidProperty_ReturnsOneErrorWithCamelCaseField()
    {
        var errors = AttributeValidator.Validate(new Sample { Strike = 0m });

        var error = Assert.Single(errors);
        Assert.Equal("validation.positive", error.Code);
        Assert.Equal("strike", error.Field);
        Assert.Equal("Strike must be greater than zero.", error.Message);
    }

    [Fact]
    public void Validate_SeveralInvalidProperties_ReturnsAllErrorsInNameOrder()
    {
        var errors = AttributeValidator.Validate(new Sample { Strike = -1m, Count = 0 });

        Assert.Equal(
            new string?[] { "count", "strike" },
            errors.Select(e => e.Field).ToArray());
    }

    [Fact]
    public void Validate_IgnoresPropertiesWithoutTheAttribute()
    {
        var errors = AttributeValidator.Validate(new Sample { Unmarked = -5m });

        Assert.Empty(errors);
    }

    [Fact]
    public void Validate_UsesTheAttributesCustomMessage()
    {
        var error = Assert.Single(AttributeValidator.Validate(new CustomMessageSample()));

        Assert.Equal("Notional must be positive.", error.Message);
        Assert.Equal("notional", error.Field);
    }

    [Fact]
    public void Validate_NullInstance_Throws() =>
        Assert.Throws<ArgumentNullException>(() => AttributeValidator.Validate(null!));

    [Fact]
    public void Validate_PositiveOnUnsupportedPropertyType_ThrowsAsProgrammerError() =>
        Assert.Throws<NotSupportedException>(
            () => AttributeValidator.Validate(new UnsupportedSample()));
}