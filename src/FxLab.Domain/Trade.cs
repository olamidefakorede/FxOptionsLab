namespace FxLab.Domain;

/// <summary>An accepted RFQ, captured at the price and Greeks the client traded on.</summary>
public sealed record Trade(
    Guid Id,
    Guid RfqId,
    IOption Option,
    Money Premium,
    Greeks GreeksAtExecution,
    DateTimeOffset ExecutedAt);