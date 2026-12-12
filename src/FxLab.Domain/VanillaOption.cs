namespace FxLab.Domain;

public sealed record VanillaOption : IOption
{
    private VanillaOption(
        CurrencyPair pair,
        OptionType type,
        decimal strike,
        DateTimeOffset expiry,
        Money notional,
        Direction direction)
    {
        Pair = pair;
        Type = type;
        Strike = strike;
        Expiry = expiry;
        Notional = notional;
        Direction = direction;
    }

    public CurrencyPair Pair { get; }
    public OptionType Type { get; }
    public decimal Strike { get; }
    public DateTimeOffset Expiry { get; }
    public Money Notional { get; }
    public Direction Direction { get; }

    public static Result<VanillaOption> Create(
        CurrencyPair pair,
        OptionType type,
        decimal strike,
        DateTimeOffset expiry,
        Money notional,
        Direction direction,
        DateTimeOffset now)
    {
        if (pair == default)
        {
            return Fail("option.pair.invalid", "Currency pair is not valid.", nameof(pair));
        }

        if (!Enum.IsDefined(type))
        {
            return Fail("option.type.invalid", "Option type is not valid.", nameof(type));
        }

        if (!Enum.IsDefined(direction))
        {
            return Fail("option.direction.invalid", "Direction is not valid.", nameof(direction));
        }

        if (strike <= 0m)
        {
            return Fail("option.strike.invalid", "Strike must be greater than zero.", nameof(strike));
        }

        if (expiry <= now)
        {
            return Fail("option.expiry.invalid", "Expiry must be in the future.", nameof(expiry));
        }

        if (notional.Amount <= 0m)
        {
            return Fail("option.notional.invalid", "Notional must be greater than zero.", nameof(notional));
        }

        return notional.Currency != pair.Base
            ? Fail(
                "option.notional.currency",
                $"Notional must be in the base currency ({pair.Base.Code}).",
                nameof(notional))
            : Result<VanillaOption>.Success(
            new VanillaOption(pair, type, strike, expiry, notional, direction));
    }

    private static Result<VanillaOption> Fail(string code, string message, string field)
        => Result<VanillaOption>.Failure(new Error(code, message, field));
}