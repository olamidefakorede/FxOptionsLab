namespace FxLab.Domain.Tests;

public class OptionTypesTests
{
    [Fact]
    public void All_ContainsVanillaOption() =>
        Assert.Contains(typeof(VanillaOption), OptionTypes.All());

    [Fact]
    public void All_DoesNotContainTheInterfaceItself() =>
        Assert.DoesNotContain(typeof(IOption), OptionTypes.All());

    [Fact]
    public void All_ReturnsOnlyConcreteTypesImplementingIOption() =>
        Assert.All(OptionTypes.All(), type =>
        {
            Assert.True(typeof(IOption).IsAssignableFrom(type));
            Assert.False(type.IsAbstract);
            Assert.False(type.IsInterface);
        });
}