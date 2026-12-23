using FxLab.Domain;

namespace FxLab.MarketData;

/// <summary>Initial conditions and annualised GBM parameters for one simulated FX pair.</summary>
public readonly record struct SimulatedPair(
    CurrencyPair Pair,
    decimal InitialMid,
    double Drift,
    double Volatility);