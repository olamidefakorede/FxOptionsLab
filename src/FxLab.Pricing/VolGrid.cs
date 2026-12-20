using FxLab.Domain;

namespace FxLab.Pricing;

/// <summary>
/// Vols for one pair on a rectangular grid: <c>Vols[i][j]</c> is the vol at <c>Tenors[i]</c>
/// and <c>Strikes[j]</c>.
/// </summary>
public sealed record VolGrid(
    IReadOnlyList<Tenor> Tenors,
    IReadOnlyList<double> Strikes,
    IReadOnlyList<IReadOnlyList<double>> Vols);