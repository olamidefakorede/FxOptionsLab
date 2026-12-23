namespace FxLab.MarketData;

/// <summary>Produces standard-normal samples for stochastic market simulations.</summary>
public interface IRandomSource
{
    double NextStandardNormal();
}