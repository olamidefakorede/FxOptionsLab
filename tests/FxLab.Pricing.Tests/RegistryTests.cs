namespace FxLab.Pricing.Tests;

public class RegistryTests
{
    private static Registry<string, int> NewRegistry(IEqualityComparer<string>? comparer = null) =>
        new("test.item", "item", comparer);

    [Fact]
    public void NewRegistry_IsEmpty()
    {
        var registry = NewRegistry();

        Assert.Equal(0, registry.Count);
        Assert.Empty(registry.GetKeys());
    }

    [Fact]
    public void Register_ThenResolve_ReturnsTheValue()
    {
        var registry = NewRegistry();

        var registered = registry.Register("a", 42);

        Assert.True(registered.IsSuccess);
        Assert.Equal(42, registry.Resolve("a").Value);
        Assert.Equal(1, registry.Count);
    }

    [Fact]
    public void Register_SameKeyTwice_FailsAndKeepsTheFirstValue()
    {
        var registry = NewRegistry();
        registry.Register("a", 1);

        var second = registry.Register("a", 2);

        Assert.False(second.IsSuccess);
        Assert.Equal("test.item.duplicate", second.Error.Code);
        Assert.Equal("item", second.Error.Field);
        Assert.Equal(1, registry.Resolve("a").Value);
        Assert.Equal(1, registry.Count);
    }

    [Fact]
    public void Resolve_UnknownKey_Fails()
    {
        var result = NewRegistry().Resolve("missing");

        Assert.False(result.IsSuccess);
        Assert.Equal("test.item.unknown", result.Error.Code);
        Assert.Equal("item", result.Error.Field);
    }

    [Theory]
    [InlineData("a", true)]
    [InlineData("b", false)]
    public void Contains_ReportsWhetherTheKeyIsRegistered(string key, bool expected)
    {
        var registry = NewRegistry();
        registry.Register("a", 1);

        Assert.Equal(expected, registry.Contains(key));
    }

    [Fact]
    public void GetKeys_ListsEveryRegisteredKey()
    {
        var registry = NewRegistry();
        registry.Register("a", 1);
        registry.Register("b", 2);

        Assert.Equivalent(new[] { "a", "b" }, registry.GetKeys());
    }

    [Fact]
    public void DefaultComparer_IsCaseSensitive()
    {
        var registry = NewRegistry();
        registry.Register("a", 1);

        Assert.False(registry.Resolve("A").IsSuccess);
    }

    [Fact]
    public void CaseInsensitiveComparer_TreatsDifferentCasesAsTheSameKey()
    {
        var registry = NewRegistry(StringComparer.OrdinalIgnoreCase);
        registry.Register("a", 1);

        Assert.Equal(1, registry.Resolve("A").Value);
        Assert.Equal("test.item.duplicate", registry.Register("A", 2).Error.Code);
    }

    [Fact]
    public void Register_WithANullValue_ThrowsBecauseItIsABug()
    {
        var registry = new Registry<string, object>("test.item", "item");

        Assert.Throws<ArgumentNullException>(() => registry.Register("a", null!));
    }
}