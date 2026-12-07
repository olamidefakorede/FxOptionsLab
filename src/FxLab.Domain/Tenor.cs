using System.Globalization;

namespace FxLab.Domain;

public readonly record struct Tenor : IComparable<Tenor>
{
    public int Days { get; }

    public Tenor(int days)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(days);
        Days = days;
    }

    public static Tenor Parse(string text)
    {
        if (!TryParse(text, out var tenor))
        {
            throw new FormatException($"'{text}' is not a valid tenor.");
        }

        return tenor;
    }

    public static bool TryParse(string? text, out Tenor tenor)
    {
        tenor = default;

        var trimmed = text?.Trim().ToUpperInvariant();
        if (string.IsNullOrEmpty(trimmed) || trimmed.Length < 2)
        {
            return false;
        }

        var multiplier = trimmed[^1] switch
        {
            'D' => 1,
            'W' => 7,
            'M' => 30,
            'Y' => 365,
            _ => 0
        };

        if (multiplier == 0 ||
            !int.TryParse(trimmed[..^1], NumberStyles.None, CultureInfo.InvariantCulture, out var count) ||
            count == 0)
        {
            return false;
        }

        var days = (long)count * multiplier;
        if (days > int.MaxValue)
        {
            return false;
        }

        tenor = new Tenor((int)days);
        return true;
    }

    public int CompareTo(Tenor other) => Days.CompareTo(other.Days);

    public static bool operator <(Tenor left, Tenor right) => left.CompareTo(right) < 0;
    public static bool operator >(Tenor left, Tenor right) => left.CompareTo(right) > 0;
    public static bool operator <=(Tenor left, Tenor right) => left.CompareTo(right) <= 0;
    public static bool operator >=(Tenor left, Tenor right) => left.CompareTo(right) >= 0;

    public override string ToString() => $"{Days}D";
}