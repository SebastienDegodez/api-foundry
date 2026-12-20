using System.Collections;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The divergences of an API no team accepted, each dated by the hour a pass first saw it (EP-001-S21), first-class
/// collection; none when no traffic was observed, or when every divergence was accepted.
/// </summary>
public sealed class SeenDivergences : IEnumerable<SeenDivergence>, IEquatable<SeenDivergences>
{
    private readonly IReadOnlyList<SeenDivergence> seen;

    private SeenDivergences(IEnumerable<SeenDivergence> seen)
    {
        this.seen = [.. seen];
    }

    /// <summary>No divergence seen.</summary>
    public static SeenDivergences None { get; } = new([]);

    /// <summary>These divergences, in the order given.</summary>
    public static SeenDivergences Of(IEnumerable<SeenDivergence> seen) => new(seen);

    /// <summary>Two lists of the same divergences in the same order are the same.</summary>
    public bool Equals(SeenDivergences? other) => other is not null && seen.SequenceEqual(other.seen);

    public override bool Equals(object? obj) => Equals(obj as SeenDivergences);

    public override int GetHashCode() => seen.Count;

    public IEnumerator<SeenDivergence> GetEnumerator() => seen.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
