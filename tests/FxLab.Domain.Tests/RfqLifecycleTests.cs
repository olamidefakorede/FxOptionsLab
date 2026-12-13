namespace FxLab.Domain.Tests;

public class RfqLifecycleTests
{
    public enum RfqOperation { ApplyQuote, Accept, Reject, Expire, Cancel }

    private static readonly DateTimeOffset Now = TestData.Now;
    private static readonly Guid RfqId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid TradeId = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly Currency Usd = new("USD");

    // The expected state machine, written out independently of Rfq's own table.
    private static readonly Dictionary<(RfqState, RfqOperation), RfqState> Legal = new()
    {
        [(RfqState.Requested, RfqOperation.ApplyQuote)] = RfqState.Quoted,
        [(RfqState.Requested, RfqOperation.Cancel)] = RfqState.Cancelled,
        [(RfqState.Quoted, RfqOperation.ApplyQuote)] = RfqState.Quoted,
        [(RfqState.Quoted, RfqOperation.Accept)] = RfqState.Accepted,
        [(RfqState.Quoted, RfqOperation.Reject)] = RfqState.Rejected,
        [(RfqState.Quoted, RfqOperation.Expire)] = RfqState.Expired,
        [(RfqState.Quoted, RfqOperation.Cancel)] = RfqState.Cancelled,
    };

    // ---- helpers ----

    private static Rfq NewRfq() =>
        Rfq.Create(RfqId, "CLIENT-1", TestData.ValidOption(), Now).Value;

    private static Quote NewQuote(long sequence = 1, int validForSeconds = 5) => new(
        Guid.NewGuid(),
        RfqId,
        sequence,
        new Money(12_500m, Usd),
        new Greeks(0.55m, 0.02m, 1200m, -35m),
        Now.AddSeconds(validForSeconds));

    private static (Rfq Rfq, Quote Quote) QuotedRfq(int validForSeconds = 5)
    {
        var rfq = NewRfq();
        var quote = NewQuote(validForSeconds: validForSeconds);
        rfq.ApplyQuote(quote, Now);
        return (rfq, quote);
    }

    // Reaches each state by calling the real methods, never by setting State directly.
    private static Rfq InState(RfqState state)
    {
        if (state == RfqState.Requested)
        {
            return NewRfq();
        }

        var (rfq, quote) = QuotedRfq();

        switch (state)
        {
            case RfqState.Quoted: break;
            case RfqState.Accepted: rfq.Accept(quote.Id, TradeId, Now); break;
            case RfqState.Rejected: rfq.Reject(); break;
            case RfqState.Expired: rfq.Expire(quote.ValidUntil); break;
            case RfqState.Cancelled: rfq.Cancel(); break;
            default: throw new NotSupportedException($"No test setup for state {state}.");
        }

        Assert.Equal(state, rfq.State);   // setup sanity check
        return rfq;
    }

    private static Result<Unit> Execute(Rfq rfq, RfqOperation operation) => operation switch
    {
        RfqOperation.ApplyQuote => rfq.ApplyQuote(NewQuote(sequence: (rfq.LatestQuote?.Sequence ?? 0) + 1), Now),
        RfqOperation.Accept => rfq.Accept(rfq.LatestQuote?.Id ?? Guid.NewGuid(), TradeId, Now).Map(_ => Unit.Value),
        RfqOperation.Reject => rfq.Reject(),
        RfqOperation.Expire => rfq.Expire(Now.AddSeconds(10)),
        RfqOperation.Cancel => rfq.Cancel(),
        _ => throw new ArgumentOutOfRangeException(nameof(operation))
    };

    private static void AssertFails<T>(Result<T> result, string code, string? field = null)
    {
        Assert.True(result.IsFailure);
        Assert.Equal(code, result.Error.Code);
        Assert.Equal(field, result.Error.Field);
    }

    // ---- the matrix: every state x every operation ----

    public static TheoryData<RfqState, RfqOperation> IllegalCombinations()
    {
        var data = new TheoryData<RfqState, RfqOperation>();
        foreach (var state in Enum.GetValues<RfqState>())
        {
            foreach (var operation in Enum.GetValues<RfqOperation>())
            {
                if (!Legal.ContainsKey((state, operation)))
                {
                    data.Add(state, operation);
                }
            }
        }

        return data;
    }

    public static TheoryData<RfqState, RfqOperation, RfqState> LegalCombinations()
    {
        var data = new TheoryData<RfqState, RfqOperation, RfqState>();
        foreach (var ((state, operation), expected) in Legal)
        {
            data.Add(state, operation, expected);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(IllegalCombinations))]
    public void Matrix_IllegalTransition_FailsAndLeavesRfqUntouched(RfqState state, RfqOperation operation)
    {
        var rfq = InState(state);
        var quoteBefore = rfq.LatestQuote;

        var result = Execute(rfq, operation);

        AssertFails(result, "rfq.transition.illegal");
        Assert.Equal(state, rfq.State);
        Assert.Equal(quoteBefore, rfq.LatestQuote);
    }

    [Theory]
    [MemberData(nameof(LegalCombinations))]
    public void Matrix_LegalTransition_SucceedsAndMovesToExpectedState(
        RfqState state, RfqOperation operation, RfqState expected)
    {
        var rfq = InState(state);

        var result = Execute(rfq, operation);

        Assert.True(result.IsSuccess);
        Assert.Equal(expected, rfq.State);
    }

    // ---- Reject and Cancel ----

    [Fact]
    public void Reject_FromQuoted_MovesToRejectedAndKeepsLatestQuote()
    {
        var (rfq, quote) = QuotedRfq();

        var result = rfq.Reject();

        Assert.True(result.IsSuccess);
        Assert.Equal(RfqState.Rejected, rfq.State);
        Assert.Equal(quote, rfq.LatestQuote);
    }

    [Fact]
    public void Cancel_FromRequested_MovesToCancelled()
    {
        var rfq = NewRfq();

        var result = rfq.Cancel();

        Assert.True(result.IsSuccess);
        Assert.Equal(RfqState.Cancelled, rfq.State);
    }

    [Fact]
    public void Cancel_FromQuoted_MovesToCancelledAndKeepsLatestQuote()
    {
        var (rfq, quote) = QuotedRfq();

        var result = rfq.Cancel();

        Assert.True(result.IsSuccess);
        Assert.Equal(RfqState.Cancelled, rfq.State);
        Assert.Equal(quote, rfq.LatestQuote);
    }

    // ---- Expire ----

    [Fact]
    public void Expire_ExactlyAtQuoteValidity_MovesToExpired()
    {
        var (rfq, quote) = QuotedRfq();

        var result = rfq.Expire(quote.ValidUntil);

        Assert.True(result.IsSuccess);
        Assert.Equal(RfqState.Expired, rfq.State);
    }

    [Fact]
    public void Expire_BeforeQuoteValidity_FailsAndStaysQuoted()
    {
        var (rfq, quote) = QuotedRfq();

        var result = rfq.Expire(quote.ValidUntil.AddTicks(-1));

        AssertFails(result, "rfq.expire.too_early");
        Assert.Equal(RfqState.Quoted, rfq.State);
        Assert.Equal(quote, rfq.LatestQuote);
    }

    [Fact]
    public void Expire_WithStaleTimerFromEarlierQuote_FailsBecauseLatestQuoteIsStillValid()
    {
        var (rfq, first) = QuotedRfq(validForSeconds: 5);
        var refreshed = NewQuote(sequence: 2, validForSeconds: 8);
        rfq.ApplyQuote(refreshed, Now.AddSeconds(3));

        // The timer set for the first quote fires after that quote's validity has passed.
        var result = rfq.Expire(first.ValidUntil.AddSeconds(1));

        AssertFails(result, "rfq.expire.too_early");
        Assert.Equal(RfqState.Quoted, rfq.State);
        Assert.Equal(refreshed, rfq.LatestQuote);
    }

    // ---- Accept ----

    [Fact]
    public void Accept_LatestValidQuote_MovesToAcceptedAndReturnsTradeFromThatQuote()
    {
        var (rfq, quote) = QuotedRfq();
        var executedAt = Now.AddSeconds(1);

        var result = rfq.Accept(quote.Id, TradeId, executedAt);

        Assert.True(result.IsSuccess);
        var trade = result.Value;
        Assert.Equal(TradeId, trade.Id);
        Assert.Equal(RfqId, trade.RfqId);
        Assert.Equal(rfq.Option, trade.Option);
        Assert.Equal(quote.Premium, trade.Premium);
        Assert.Equal(quote.Greeks, trade.GreeksAtExecution);
        Assert.Equal(executedAt, trade.ExecutedAt);
        Assert.Equal(RfqState.Accepted, rfq.State);
    }

    [Fact]
    public void Accept_UnknownQuoteId_FailsAndStaysQuoted()
    {
        var (rfq, quote) = QuotedRfq();

        var result = rfq.Accept(Guid.NewGuid(), TradeId, Now);

        AssertFails(result, "rfq.accept.quote_mismatch", "quoteId");
        Assert.Equal(RfqState.Quoted, rfq.State);
        Assert.Equal(quote, rfq.LatestQuote);
    }

    [Fact]
    public void Accept_OutdatedQuoteAfterRefresh_FailsAndStaysQuoted()
    {
        var (rfq, first) = QuotedRfq();
        var second = NewQuote(sequence: 2);
        rfq.ApplyQuote(second, Now.AddSeconds(1));

        var result = rfq.Accept(first.Id, TradeId, Now.AddSeconds(2));

        AssertFails(result, "rfq.accept.quote_mismatch", "quoteId");
        Assert.Equal(RfqState.Quoted, rfq.State);
        Assert.Equal(second, rfq.LatestQuote);
    }

    [Fact]
    public void Accept_ExactlyAtQuoteValidity_FailsBecauseQuoteHasExpired()
    {
        var (rfq, quote) = QuotedRfq();

        var result = rfq.Accept(quote.Id, TradeId, quote.ValidUntil);

        AssertFails(result, "rfq.quote.expired", "quote");
        Assert.Equal(RfqState.Quoted, rfq.State);
    }

    [Fact]
    public void Accept_OneTickBeforeQuoteValidity_Succeeds()
    {
        var (rfq, quote) = QuotedRfq();

        var result = rfq.Accept(quote.Id, TradeId, quote.ValidUntil.AddTicks(-1));

        Assert.True(result.IsSuccess);
        Assert.Equal(RfqState.Accepted, rfq.State);
    }

    [Fact]
    public void Accept_WithEmptyTradeId_FailsAndStaysQuoted()
    {
        var (rfq, quote) = QuotedRfq();

        var result = rfq.Accept(quote.Id, Guid.Empty, Now);

        AssertFails(result, "rfq.trade.id_invalid", "tradeId");
        Assert.Equal(RfqState.Quoted, rfq.State);
    }

    [Fact]
    public void Accept_SecondTime_FailsAsIllegalTransition()
    {
        var (rfq, quote) = QuotedRfq();
        rfq.Accept(quote.Id, TradeId, Now);

        var result = rfq.Accept(quote.Id, Guid.NewGuid(), Now);

        AssertFails(result, "rfq.transition.illegal");
        Assert.Equal(RfqState.Accepted, rfq.State);
    }

    [Fact]
    public void Accept_AfterExpired_FailsAsIllegalTransition()
    {
        // The example from FR-13 AC1: Expired -> Accepted must be rejected.
        var (rfq, quote) = QuotedRfq();
        rfq.Expire(quote.ValidUntil);

        var result = rfq.Accept(quote.Id, TradeId, quote.ValidUntil);

        AssertFails(result, "rfq.transition.illegal");
        Assert.Equal(RfqState.Expired, rfq.State);
    }
}