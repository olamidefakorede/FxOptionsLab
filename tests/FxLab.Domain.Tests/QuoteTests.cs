namespace FxLab.Domain.Tests;

public class QuoteTests
{
    private static readonly Guid QuoteId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid RfqId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Currency Usd = new("USD");

    private static Quote Sample() => new(
        QuoteId,
        RfqId,
        1,
        new Money(12_500m, Usd),
        new Greeks(0.55m, 0.02m, 1200m, -35m),
        TestData.Now.AddSeconds(5));

    [Fact]
    public void Create_HoldsAllValues()
    {
        var quote = Sample();

        Assert.Equal(QuoteId, quote.Id);
        Assert.Equal(RfqId, quote.RfqId);
        Assert.Equal(1L, quote.Sequence);
        Assert.Equal(new Money(12_500m, Usd), quote.Premium);
        Assert.Equal(new Greeks(0.55m, 0.02m, 1200m, -35m), quote.Greeks);
        Assert.Equal(TestData.Now.AddSeconds(5), quote.ValidUntil);
    }

    [Fact]
    public void Equality_SameValues_AreEqual()
    {
        Assert.Equal(Sample(), Sample());
    }

    [Fact]
    public void Equality_DifferentSequence_AreNotEqual()
    {
        Assert.NotEqual(Sample(), Sample() with { Sequence = 2 });
    }

    [Fact]
    public void With_RefreshedQuote_KeepsRfqIdAndLeavesOriginalUntouched()
    {
        var first = Sample();

        var refreshed = first with
        {
            Id = Guid.NewGuid(),
            Sequence = first.Sequence + 1,
            Premium = new Money(12_700m, Usd)
        };

        Assert.Equal(first.RfqId, refreshed.RfqId);
        Assert.Equal(2L, refreshed.Sequence);
        Assert.Equal(new Money(12_700m, Usd), refreshed.Premium);
        Assert.Equal(1L, first.Sequence);
        Assert.Equal(new Money(12_500m, Usd), first.Premium);
    }
}