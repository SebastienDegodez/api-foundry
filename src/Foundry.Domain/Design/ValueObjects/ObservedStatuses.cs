namespace Foundry.Domain.Design;

/// <summary>
/// The calls of one undocumented operation and the response statuses they got, in the order each status first
/// appeared: at most <see cref="Distinct"/> distinct statuses; every call counted (E2.18, §11 Données). A status is the
/// code the exchange kept, from <c>100</c> to <c>599</c> since Traffic observation reads no other.
/// </summary>
public sealed class ObservedStatuses
{
    internal const int Distinct = 16;

    public ObservedStatuses(IReadOnlyDictionary<int, int> counts, int calls)
    {
        Counts = OrderedMaps.Copy(counts);
        Calls = calls;
    }

    public IReadOnlyDictionary<int, int> Counts { get; }

    public int Calls { get; }

    /// <summary>One call that got that status.</summary>
    internal static ObservedStatuses Of(int status) => new(new Dictionary<int, int> { [status] = 1 }, 1);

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
    public int MostFrequent() => Counts.Aggregate((best, next) => next.Value > best.Value ? next : best).Key;
}
