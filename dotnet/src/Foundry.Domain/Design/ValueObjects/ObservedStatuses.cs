namespace Foundry.Domain.Design;

/// <summary>
/// The calls of one undocumented operation and the response statuses they got, in the order each status first
/// appeared: at most <see cref="Distinct"/> distinct statuses, a status that is not three digits from <c>100</c> to
/// <c>599</c> never kept; every call counted (E2.18, §11 Données).
/// </summary>
public sealed record ObservedStatuses
{
    internal const int Distinct = 16;
    private const int Digits = 3;

    public ObservedStatuses(IReadOnlyDictionary<string, int> counts, int calls)
    {
        Counts = OrderedMaps.Copy(counts);
        Calls = calls;
    }

    public IReadOnlyDictionary<string, int> Counts { get; }

    public int Calls { get; }

    /// <summary>One call that got that status.</summary>
    internal static ObservedStatuses Of(string status) =>
        new(Readable(status) ? new Dictionary<string, int> { [status] = 1 } : new Dictionary<string, int>(), 1);

    internal ObservedStatuses Plus(ObservedStatuses other)
    {
        var merged = OrderedMaps.Copy(Counts);
        foreach (var (status, count) in other.Counts.Where(entry => merged.ContainsKey(entry.Key) || merged.Count < Distinct))
        {
            merged[status] = merged.GetValueOrDefault(status) + count;
        }

        return new ObservedStatuses(merged, Calls + other.Calls);
    }

    /// <summary>The status most calls got, the first to appear among equals.</summary>
    public string? MostFrequent() =>
        Counts.Count == 0 ? null : Counts.Aggregate((best, next) => next.Value > best.Value ? next : best).Key;

    public bool Equals(ObservedStatuses? other) =>
        other is not null && Calls == other.Calls && OrderedMaps.SameEntries(Counts, other.Counts);

    public override int GetHashCode() => HashCode.Combine(OrderedMaps.EntriesHash(Counts), Calls);

    private static bool Readable(string status) =>
        status.Length == Digits && status[0] >= '1' && status[0] <= '5' && char.IsDigit(status[1]) && char.IsDigit(status[2]);
}
