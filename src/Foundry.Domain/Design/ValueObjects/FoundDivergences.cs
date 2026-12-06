namespace Foundry.Domain.Design;

/// <summary>
/// The divergences of one operation (E2.9): the first <see cref="MostListed"/> to appear listed, each with its tally;
/// the others counted, at most <see cref="MostCounted"/>, so that what is kept stays bounded whatever the traffic (§11
/// Données).
/// </summary>
internal sealed class FoundDivergences
{
    internal const int MostListed = 50;
    internal const int MostCounted = 1_000;

    private readonly OrderedDictionary<DivergenceKey, DivergenceTally> listed = [];
    private readonly HashSet<DivergenceKey> unlisted = [];

    internal void Add(Finding finding, string? trace)
    {
        DivergenceKey key = finding.Key;
        if (listed.ContainsKey(key) || listed.Count < MostListed)
        {
            TallyOf(key, finding.Detail).Add(finding.Detail, trace);
            return;
        }

        if (unlisted.Count < MostCounted)
        {
            unlisted.Add(key);
        }
    }

    internal IReadOnlyList<ListedDivergence> Listed() => [.. listed.Select(found => new ListedDivergence(found.Key, found.Value))];

    internal int Unlisted() => unlisted.Count;

    internal bool Any() => listed.Count != 0;

    /// <summary>Breaking when one of them is, listed or not; none without divergence.</summary>
    internal DivergenceImpact? Impact()
    {
        var impacts = listed.Keys.Concat(unlisted).Select(key => key.Rule.Impact).ToList();
        return impacts.Count == 0 ? null : impacts.Aggregate((worst, impact) => worst.Worst(impact));
    }

    private DivergenceTally TallyOf(DivergenceKey key, FindingDetail detail)
    {
        if (!listed.TryGetValue(key, out var tally))
        {
            tally = new DivergenceTally(detail.Declared);
            listed[key] = tally;
        }

        return tally;
    }
}
