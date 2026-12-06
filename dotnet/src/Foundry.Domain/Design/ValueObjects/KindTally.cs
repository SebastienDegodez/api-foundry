namespace Foundry.Domain.Design;

/// <summary>How many values of each kind a place observed. Integers and numbers together are numbers (PRD §8).</summary>
internal sealed class KindTally
{
    private readonly SortedDictionary<ObservedKind, int> counts = [];

    internal void Add(ObservedKind kind) => counts[kind] = counts.GetValueOrDefault(kind) + 1;

    /// <summary>How many values were observed, masked ones included.</summary>
    internal int Present() => counts.Values.Sum();

    internal int Masked() => counts.GetValueOrDefault(ObservedKind.Masked, 0);

    internal void MergeInto(KindTally target)
    {
        foreach (var (kind, count) in counts)
        {
            target.counts[kind] = target.counts.GetValueOrDefault(kind) + count;
        }
    }

    internal int Objects() => counts.GetValueOrDefault(ObservedKind.Object, 0);

    /// <summary>The types observed, an integer counted a number when numbers were seen too.</summary>
    internal KindShares Shares()
    {
        var typed = new SortedDictionary<ObservedKind, int>(counts);
        typed.Remove(ObservedKind.Masked);
        if (typed.TryGetValue(ObservedKind.Number, out int numbers))
        {
            typed[ObservedKind.Number] = numbers + typed.GetValueOrDefault(ObservedKind.Integer, 0);
            typed.Remove(ObservedKind.Integer);
        }

        return new KindShares(typed.Select(entry => new KindShare(entry.Key, entry.Value)));
    }
}
