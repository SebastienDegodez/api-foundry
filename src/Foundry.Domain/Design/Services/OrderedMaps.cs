namespace Foundry.Domain.Design;

/// <summary>
/// What the Java <c>LinkedHashMap</c> copies of the design types need: a copy that keeps the order of insertion, and the
/// equality of two maps by their entries, whatever their order, as <c>Map.equals</c> reads it.
/// </summary>
internal static class OrderedMaps
{
    /// <summary>A copy in the order of the entries; a key met twice keeps its first place and its last value.</summary>
    internal static OrderedDictionary<TKey, TValue> Copy<TKey, TValue>(IEnumerable<KeyValuePair<TKey, TValue>> entries)
        where TKey : notnull
    {
        var copy = new OrderedDictionary<TKey, TValue>();
        foreach (var entry in entries)
        {
            copy[entry.Key] = entry.Value;
        }

        return copy;
    }

    /// <summary>Whether both hold the same keys with equal values, in any order.</summary>
    internal static bool SameEntries<TKey, TValue>(IReadOnlyDictionary<TKey, TValue> left, IReadOnlyDictionary<TKey, TValue> right)
        where TKey : notnull =>
        left.Count == right.Count
        && left.All(entry => right.TryGetValue(entry.Key, out var other) && EqualityComparer<TValue>.Default.Equals(entry.Value, other));

    /// <summary>A hash that does not depend on the order of the entries.</summary>
    internal static int EntriesHash<TKey, TValue>(IReadOnlyDictionary<TKey, TValue> entries)
        where TKey : notnull =>
        entries.Aggregate(0, (sum, entry) => unchecked(sum + HashCode.Combine(entry.Key, entry.Value)));
}
