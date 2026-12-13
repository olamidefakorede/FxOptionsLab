using System.Reflection;

namespace FxLab.Domain;

public static class AttributeValidator
{
    /// <summary>Checks every [Positive] property and returns all failures (empty means valid).</summary>
    public static IReadOnlyList<Error> Validate(object instance)
    {
        ArgumentNullException.ThrowIfNull(instance);

        var errors = new List<Error>();

        var properties = instance.GetType()
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .OrderBy(p => p.Name, StringComparer.Ordinal);   // fixed order, so results are predictable

        foreach (var property in properties)
        {
            var positive = property.GetCustomAttribute<PositiveAttribute>();
            if (positive is null)
            {
                continue;
            }

            if (!positive.IsValid(property.GetValue(instance)))
            {
                errors.Add(new Error(
                    "validation.positive",
                    positive.Message ?? $"{property.Name} must be greater than zero.",
                    ToFieldName(property.Name)));
            }
        }

        return errors;
    }

    // "Strike" -> "strike", matching the camelCase field names used elsewhere.
    private static string ToFieldName(string propertyName) =>
        char.ToLowerInvariant(propertyName[0]) + propertyName[1..];
}