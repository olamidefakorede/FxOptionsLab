namespace FxLab.Domain;

public sealed record Error(string Code, string Message, string? Field = null);