using FxLab.Domain;

namespace FxLab.Pricing;

/// <summary>
/// A keyed lookup of named things, filled at start-up and then read. Not safe for concurrent
/// registration. Failures carry the codes <c>{codePrefix}.duplicate</c> and <c>{codePrefix}.unknown</c>.
/// </summary>
public class Registry<TKey, TValue>
    where TKey : notnull
{
    private readonly Dictionary<TKey, TValue> _items;
    private readonly string _codePrefix;
    private readonly string _field;

    public Registry(string codePrefix, string field, IEqualityComparer<TKey>? comparer = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(codePrefix);
        ArgumentException.ThrowIfNullOrWhiteSpace(field);

        _codePrefix = codePrefix;
        _field = field;
        _items = new Dictionary<TKey, TValue>(comparer);
    }

    public int Count => _items.Count;

    public bool Contains(TKey key) => _items.ContainsKey(key);

    /// <summary>A snapshot of the registered keys, in no particular order.</summary>
    public IReadOnlyList<TKey> GetKeys() => _items.Keys.ToList();

    public Result<Unit> Register(TKey key, TValue value)
    {
        ArgumentNullException.ThrowIfNull(value);

        return _items.TryAdd(key, value)
            ? Result<Unit>.Success(Unit.Value)
            : Result<Unit>.Failure(
                new Error($"{_codePrefix}.duplicate", $"'{key}' is already registered.", _field));
    }

    public Result<TValue> Resolve(TKey key) =>
        _items.TryGetValue(key, out var value)
            ? Result<TValue>.Success(value)
            : Result<TValue>.Failure(
                new Error($"{_codePrefix}.unknown", $"'{key}' is not registered.", _field));
}