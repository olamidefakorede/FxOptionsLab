namespace FxLab.Domain;

public static class OptionTypes
{
    /// <summary>Every concrete class in the Domain assembly that implements <see cref="IOption"/>.</summary>
    public static IReadOnlyList<Type> All() =>
        typeof(IOption).Assembly
            .GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false } && typeof(IOption).IsAssignableFrom(t))
            .OrderBy(t => t.FullName, StringComparer.Ordinal)
            .ToList();
}