using FxLab.Domain;

namespace FxLab.Pricing;

/// <summary>Supplies implied vols (as decimals, 0.10 = 10%) by pair, tenor and absolute strike.</summary>
public interface IVolSurface
{
    Result<double> GetVol(CurrencyPair pair, Tenor tenor, double strike);
}