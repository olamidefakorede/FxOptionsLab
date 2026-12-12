namespace FxLab.Domain.Tests;

public class TradeTests
{
    private static readonly Guid TradeId = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly Guid RfqId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    private static Trade Sample() => new(
        TradeId,
        RfqId,
        TestData.ValidOption(),
        new Money(12_500m, new Currency("USD")),
        new Greeks(0.55m, 0.02m, 1200m, -35m),
        TestData.Now);

    [Fact]
    public void Create_HoldsAllValues()
    {
        var trade = Sample();

        Assert.Equal(TradeId, trade.Id);
        Assert.Equal(RfqId, trade.RfqId);
        Assert.Equal(TestData.ValidOption(), trade.Option);
        Assert.Equal(new Money(12_500m, new Currency("USD")), trade.Premium);
        Assert.Equal(new Greeks(0.55m, 0.02m, 1200m, -35m), trade.GreeksAtExecution);
        Assert.Equal(TestData.Now, trade.ExecutedAt);
    }

    [Fact]
    public void Equality_SameValues_AreEqual()
    {
        // Sample() builds a separate option each call, so this also proves
        // equality works through the nested VanillaOption record.
        Assert.Equal(Sample(), Sample());
    }
}