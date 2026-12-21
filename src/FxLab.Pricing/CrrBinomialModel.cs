using FxLab.Domain;

namespace FxLab.Pricing;

/// <summary>Prices European vanilla options using a Cox-Ross-Rubinstein binomial tree.</summary>
public sealed class CrrBinomialModel : IPricingModel
{
    public const string ModelName = "CrrBinomial";
    public const int DefaultSteps = 256;
    public const int MaximumSteps = 4096;

    private readonly int _steps;

    public CrrBinomialModel(int steps = DefaultSteps)
    {
        if (steps < 2 || steps > MaximumSteps)
        {
            throw new ArgumentOutOfRangeException(
                nameof(steps),
                steps,
                $"Step count must be between 2 and {MaximumSteps}.");
        }

        _steps = steps;
    }

    public string Name => ModelName;

    public bool Supports(IOption option)
    {
        ArgumentNullException.ThrowIfNull(option);

        return option is VanillaOption;
    }

    /// <summary>
    /// Calculates price and tree delta/gamma; vega and theta use centered finite differences.
    /// The caller must pass a validated input.
    /// </summary>
    public PricingResult Calculate(in PricingInput input)
    {
        if (input.TimeToExpiry == 0.0)
        {
            var sign = input.Type switch
            {
                OptionType.Call => 1.0,
                OptionType.Put => -1.0,
                _ => double.NaN,
            };
            var intrinsic = Math.Max(sign * (input.Spot - input.Strike), 0.0);
            return new PricingResult(intrinsic, sign * (input.Spot - input.Strike) > 0.0 ? sign : 0.0, 0.0, 0.0, 0.0);
        }

        var baseValues = PriceTree(input, out var delta, out var gamma);
        if (!double.IsFinite(baseValues))
        {
            return InvalidResult;
        }

        var volBump = Math.Min(Math.Max(input.Vol * 1e-4, 1e-6), input.Vol * 0.5);
        var volUp = PriceTree(input with { Vol = input.Vol + volBump }, out _, out _);
        var volDown = PriceTree(input with { Vol = input.Vol - volBump }, out _, out _);
        var vega = (volUp - volDown) / (2.0 * volBump);

        var timeBump = Math.Min(input.TimeToExpiry * 0.5, 1e-4);
        var shorterTime = PriceTree(input with { TimeToExpiry = input.TimeToExpiry - timeBump }, out _, out _);
        var theta = (shorterTime - baseValues) / timeBump;

        var result = new PricingResult(baseValues, delta, gamma, vega, theta);
        return IsFinite(result) ? result : InvalidResult;
    }

    private double PriceTree(in PricingInput input, out double delta, out double gamma)
    {
        delta = 0.0;
        gamma = 0.0;

        var steps = EffectiveSteps(input);
        if (steps < 2)
        {
            return double.NaN;
        }

        var dt = input.TimeToExpiry / steps;
        var logUp = input.Vol * Math.Sqrt(dt);
        var up = Math.Exp(logUp);
        var down = Math.Exp(-logUp);
        var growth = Math.Exp((input.DomesticRate - input.ForeignRate) * dt);
        var probability = (growth - down) / (up - down);
        var discount = Math.Exp(-input.DomesticRate * dt);

        if (!double.IsFinite(up) || !double.IsFinite(down) || !double.IsFinite(probability)
            || !double.IsFinite(discount) || probability < 0.0 || probability > 1.0)
        {
            return double.NaN;
        }

        var sign = input.Type switch
        {
            OptionType.Call => 1.0,
            OptionType.Put => -1.0,
            _ => double.NaN,
        };
        if (!double.IsFinite(sign))
        {
            return double.NaN;
        }

        Span<double> values = stackalloc double[steps + 1];
        var nodeSpot = input.Spot * Math.Exp(-steps * logUp);
        var nodeMultiplier = Math.Exp(2.0 * logUp);
        for (var node = 0; node <= steps; node++)
        {
            values[node] = Math.Max(sign * (nodeSpot - input.Strike), 0.0);
            nodeSpot *= nodeMultiplier;
        }

        double downDownValue = 0.0;
        double downUpValue = 0.0;
        double upUpValue = 0.0;
        if (steps == 2)
        {
            downDownValue = values[0];
            downUpValue = values[1];
            upUpValue = values[2];
        }

        double downValue = 0.0;
        double upValue = 0.0;
        for (var level = steps - 1; level >= 0; level--)
        {
            for (var node = 0; node <= level; node++)
            {
                values[node] = discount * (probability * values[node + 1]
                                           + (1.0 - probability) * values[node]);
            }

            if (level == 2)
            {
                downDownValue = values[0];
                downUpValue = values[1];
                upUpValue = values[2];
            }
            else if (level == 1)
            {
                downValue = values[0];
                upValue = values[1];
            }
        }

        delta = (upValue - downValue) / (input.Spot * (up - down));

        var deltaUp = (upUpValue - downUpValue) / (input.Spot * (up * up - 1.0));
        var deltaDown = (downUpValue - downDownValue) / (input.Spot * (1.0 - down * down));
        gamma = (deltaUp - deltaDown) / (0.5 * input.Spot * (up * up - down * down));

        return values[0];
    }

    private int EffectiveSteps(in PricingInput input)
    {
        var rateDifference = input.DomesticRate - input.ForeignRate;
        var scaledDifference = rateDifference / input.Vol;
        var required = input.TimeToExpiry * scaledDifference * scaledDifference;
        if (!double.IsFinite(required) || required > MaximumSteps)
        {
            return 0;
        }

        var stepsForValidProbability = Math.Max(2.0, Math.Ceiling(required) + 1.0);
        if (stepsForValidProbability > MaximumSteps)
        {
            return 0;
        }

        return Math.Max(_steps, (int)stepsForValidProbability);
    }

    private static bool IsFinite(PricingResult result) =>
        double.IsFinite(result.Price)
        && double.IsFinite(result.Delta)
        && double.IsFinite(result.Gamma)
        && double.IsFinite(result.Vega)
        && double.IsFinite(result.Theta);

    private static readonly PricingResult InvalidResult = new(
        double.NaN,
        double.NaN,
        double.NaN,
        double.NaN,
        double.NaN);
}