using System.Collections.ObjectModel;

namespace Foundry.Domain.Design;

/// <summary>
/// The rows of a scenario's <c>Examples</c> tables, in file order, each a map from column to cell text; none for a
/// plain scenario (E1.3).
/// </summary>
public sealed record ScenarioRows
{
    public ScenarioRows(IEnumerable<IEnumerable<KeyValuePair<string, string>>> rows) =>
        Rows = [.. rows.Select(row => (IReadOnlyDictionary<string, string>)new ReadOnlyDictionary<string, string>(new OrderedDictionary<string, string>(row)))];

    public IReadOnlyList<IReadOnlyDictionary<string, string>> Rows { get; }

    public static ScenarioRows None() => new([]);

    public bool Equals(ScenarioRows? other) =>
        other is not null && Rows.Count == other.Rows.Count && Rows.Zip(other.Rows).All(pair => SameRow(pair.First, pair.Second));

    public override int GetHashCode() =>
        Rows.Aggregate(0, (hash, row) => HashCode.Combine(hash, row.Aggregate(0, (sum, pair) => unchecked(sum + HashCode.Combine(pair.Key, pair.Value)))));

    private static bool SameRow(IReadOnlyDictionary<string, string> row, IReadOnlyDictionary<string, string> other) =>
        row.Count == other.Count && row.All(pair => other.TryGetValue(pair.Key, out var value) && value == pair.Value);
}
