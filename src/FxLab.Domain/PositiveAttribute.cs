namespace FxLab.Domain;

/// <summary>Marks a numeric property that must be greater than zero.</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class PositiveAttribute : Attribute
{
    /// <summary>Optional text used instead of the default error message.</summary>
    public string? Message { get; set; }

    public bool IsValid(object? value)
    {
        if (value is null)
        {
            return false;
        }

        return value switch
        {
            decimal d => d > 0m,
            int i => i > 0,
            long l => l > 0L,
            _ => throw new NotSupportedException(
                $"[Positive] does not support {value.GetType().Name}.")
        };
    }
}