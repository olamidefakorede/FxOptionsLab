namespace FxLab.Domain;

/// <summary>Sensitivities of an option position's value.</summary>
/// <param name="Delta">Change in value for a small move in spot.</param>
/// <param name="Gamma">Change in delta for a small move in spot.</param>
/// <param name="Vega">Change in value for a small move in volatility.</param>
/// <param name="Theta">Change in value as time passes.</param>
public sealed record Greeks(decimal Delta, decimal Gamma, decimal Vega, decimal Theta);