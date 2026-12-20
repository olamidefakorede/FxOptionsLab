using FxLab.Domain;

namespace FxLab.Pricing;

/// <summary>One node of a rate curve: a continuously compounded zero rate at a tenor.</summary>
public readonly record struct RatePoint(Tenor Tenor, double Rate);