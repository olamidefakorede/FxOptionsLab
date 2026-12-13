namespace FxLab.Domain.Tests;

public class RfqTests
{
    private static readonly Guid RfqId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Currency Usd = new("USD");

    private static Rfq NewRfq() =>
        Rfq.Create(RfqId, "CLIENT-1", TestData.ValidOption(), TestData.Now).Value;

    // Quote ids don't matter to these tests, so a fresh Guid is fine.
    private static Quote NewQuote(long sequence = 1, int validForSeconds = 5, Guid? rfqId = null) => new(
        Guid.NewGuid(),
        rfqId ?? RfqId,
        sequence,
        new Money(12_500m, Usd),
        new Greeks(0.55m, 0.02m, 1200m, -35m),
        TestData.Now.AddSeconds(validForSeconds));

    private static void AssertFails<T>(Result<T> result, string code, string? field = null)
    {
        Assert.True(result.IsFailure);
        Assert.Equal(code, result.Error.Code);
        Assert.Equal(field, result.Error.Field);
    }

    // ---- Create ----

    [Fact]
    public void Create_WithValidInputs_StartsInRequestedState()
    {
        var result = Rfq.Create(RfqId, "CLIENT-1", TestData.ValidOption(), TestData.Now);

        Assert.True(result.IsSuccess);
        var rfq = result.Value;
        Assert.Equal(RfqId, rfq.Id);
        Assert.Equal("CLIENT-1", rfq.ClientRef);
        Assert.Equal(TestData.ValidOption(), rfq.Option);
        Assert.Equal(TestData.Now, rfq.CreatedAt);
        Assert.Equal(RfqState.Requested, rfq.State);
        Assert.Null(rfq.LatestQuote);
    }

    [Fact]
    public void Create_TrimsClientRef()
    {
        var rfq = Rfq.Create(RfqId, "  CLIENT-1 ", TestData.ValidOption(), TestData.Now).Value;

        Assert.Equal("CLIENT-1", rfq.ClientRef);
    }

    [Fact]
    public void Create_WithEmptyId_Fails()
    {
        var result = Rfq.Create(Guid.Empty, "CLIENT-1", TestData.ValidOption(), TestData.Now);

        AssertFails(result, "rfq.id.invalid", "id");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Create_WithBlankClientRef_Fails(string? clientRef)
    {
        var result = Rfq.Create(RfqId, clientRef, TestData.ValidOption(), TestData.Now);

        AssertFails(result, "rfq.clientRef.invalid", "clientRef");
    }

    [Fact]
    public void Create_WithNullOption_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => Rfq.Create(RfqId, "CLIENT-1", null!, TestData.Now));
    }

    // ---- ApplyQuote ----

    [Fact]
    public void ApplyQuote_FirstQuote_MovesToQuotedAndStoresIt()
    {
        var rfq = NewRfq();
        var quote = NewQuote();

        var result = rfq.ApplyQuote(quote, TestData.Now);

        Assert.True(result.IsSuccess);
        Assert.Equal(RfqState.Quoted, rfq.State);
        Assert.Equal(quote, rfq.LatestQuote);
    }

    [Fact]
    public void ApplyQuote_NewerQuote_ReplacesLatestAndStaysQuoted()
    {
        var rfq = NewRfq();
        rfq.ApplyQuote(NewQuote(sequence: 1), TestData.Now);
        var second = NewQuote(sequence: 2);

        var result = rfq.ApplyQuote(second, TestData.Now.AddSeconds(1));

        Assert.True(result.IsSuccess);
        Assert.Equal(RfqState.Quoted, rfq.State);
        Assert.Equal(second, rfq.LatestQuote);
    }

    [Fact]
    public void ApplyQuote_ForDifferentRfq_FailsAndLeavesRfqUntouched()
    {
        var rfq = NewRfq();

        var result = rfq.ApplyQuote(NewQuote(rfqId: Guid.NewGuid()), TestData.Now);

        AssertFails(result, "rfq.quote.rfq_mismatch", "quote");
        Assert.Equal(RfqState.Requested, rfq.State);
        Assert.Null(rfq.LatestQuote);
    }

    [Theory]
    [InlineData(0)]    // valid until exactly now counts as expired
    [InlineData(-5)]
    public void ApplyQuote_QuoteAlreadyExpired_FailsAndLeavesRfqUntouched(int validForSeconds)
    {
        var rfq = NewRfq();

        var result = rfq.ApplyQuote(NewQuote(validForSeconds: validForSeconds), TestData.Now);

        AssertFails(result, "rfq.quote.expired", "quote");
        Assert.Equal(RfqState.Requested, rfq.State);
        Assert.Null(rfq.LatestQuote);
    }

    [Theory]
    [InlineData(2L)]   // same sequence as the latest quote
    [InlineData(1L)]   // older than the latest quote
    public void ApplyQuote_SequenceNotHigherThanLatest_FailsAndKeepsLatest(long sequence)
    {
        var rfq = NewRfq();
        var latest = NewQuote(sequence: 2);
        rfq.ApplyQuote(latest, TestData.Now);

        var result = rfq.ApplyQuote(NewQuote(sequence: sequence), TestData.Now);

        AssertFails(result, "rfq.quote.stale", "quote");
        Assert.Equal(RfqState.Quoted, rfq.State);
        Assert.Equal(latest, rfq.LatestQuote);
    }

    [Fact]
    public void ApplyQuote_NullQuote_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => NewRfq().ApplyQuote(null!, TestData.Now));
    }
}