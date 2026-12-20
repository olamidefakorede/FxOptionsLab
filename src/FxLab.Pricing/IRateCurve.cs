using FxLab.Domain;

namespace FxLab.Pricing;

/// <summary>Supplies continuously compounded zero rates by currency and tenor.</summary>
public interface IRateCurve
{
    Result<double> GetRate(Currency currency, Tenor tenor);
}