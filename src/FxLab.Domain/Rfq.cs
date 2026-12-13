namespace FxLab.Domain;

public sealed class Rfq
{
    private Rfq(Guid id, string clientRef, IOption option, DateTimeOffset createdAt)
    {
        Id = id;
        ClientRef = clientRef;
        Option = option;
        CreatedAt = createdAt;
        State = RfqState.Requested;
    }

    public Guid Id { get; }
    public string ClientRef { get; }
    public IOption Option { get; }
    public DateTimeOffset CreatedAt { get; }
    public RfqState State { get; private set; }
    public Quote? LatestQuote { get; private set; }

    public static Result<Rfq> Create(Guid id, string? clientRef, IOption option, DateTimeOffset createdAt)
    {
        ArgumentNullException.ThrowIfNull(option);

        if (id == Guid.Empty)
        {
            return Fail<Rfq>("rfq.id.invalid", "RFQ id must not be empty.", nameof(id));
        }

        if (string.IsNullOrWhiteSpace(clientRef))
        {
            return Fail<Rfq>("rfq.clientRef.invalid", "Client reference is required.", nameof(clientRef));
        }

        return Result<Rfq>.Success(new Rfq(id, clientRef.Trim(), option, createdAt));
    }

    public Result<Unit> ApplyQuote(Quote quote, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(quote);

        var transition = Transition(RfqCommand.ApplyQuote);
        if (transition.IsFailure)
        {
            return Result<Unit>.Failure(transition.Error);
        }

        if (quote.RfqId != Id)
        {
            return Fail<Unit>("rfq.quote.rfq_mismatch", "Quote belongs to a different RFQ.", nameof(quote));
        }

        if (quote.ValidUntil <= now)
        {
            return Fail<Unit>("rfq.quote.expired", "Quote has already expired.", nameof(quote));
        }

        if (LatestQuote is not null && quote.Sequence <= LatestQuote.Sequence)
        {
            return Fail<Unit>("rfq.quote.stale", "Quote is older than the latest quote.", nameof(quote));
        }

        // Every check passed, so only now do we change anything.
        State = transition.Value;
        LatestQuote = quote;
        return Result<Unit>.Success(Unit.Value);
    }

    // The whole state machine in one table: (current state, command) -> next state.
    // null means the transition is illegal.
    private static RfqState? Next(RfqState state, RfqCommand command) =>
        (state, command) switch
        {
            (RfqState.Requested or RfqState.Quoted, RfqCommand.ApplyQuote) => RfqState.Quoted,
            (RfqState.Quoted, RfqCommand.Accept) => RfqState.Accepted,
            (RfqState.Quoted, RfqCommand.Reject) => RfqState.Rejected,
            (RfqState.Quoted, RfqCommand.Expire) => RfqState.Expired,
            (RfqState.Requested or RfqState.Quoted, RfqCommand.Cancel) => RfqState.Cancelled,
            _ => null
        };

    private Result<RfqState> Transition(RfqCommand command) =>
        Next(State, command) is { } next
            ? Result<RfqState>.Success(next)
            : Fail<RfqState>(
                "rfq.transition.illegal",
                $"Cannot apply {command} while the RFQ is {State}.");

    private static Result<T> Fail<T>(string code, string message, string? field = null)
        => Result<T>.Failure(new Error(code, message, field));
}