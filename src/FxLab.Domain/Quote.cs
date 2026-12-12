namespace FxLab.Domain;

/// <summary>A price offered to a client for an RFQ, valid until <paramref name="ValidUntil"/>.</summary>
public sealed record Quote(
    Guid Id,
    Guid RfqId,
    long Sequence,
    Money Premium,
    Greeks Greeks,
    DateTimeOffset ValidUntil);