namespace Foundry.Domain.Contract;

/// <summary>The facts of a contract's shape, each once, in the order of the contract (E1.14).</summary>
public sealed record ShapeFacts
{
    public ShapeFacts(IEnumerable<ShapeFact> values) => Values = [.. values.Distinct()];

    public IReadOnlyList<ShapeFact> Values { get; }

    public bool Equals(ShapeFacts? other) => other is not null && Values.SequenceEqual(other.Values);

    public override int GetHashCode() => Values.Aggregate(0, (hash, fact) => HashCode.Combine(hash, fact));

    /// <summary>Each fact in its canonical form (<see cref="ShapeFact.Canonical"/>), in ordinal order, one a line (FR-301).</summary>
    // Stryker disable once Linq : the print only needs an order that does not depend on the contract's; the descending ordinal order is one too, and a print is only compared with prints this same code computes
    public string Canonical() => string.Join('\n', Values.Select(fact => fact.Canonical()).Order(StringComparer.Ordinal));

    /// <summary>The facts of this shape the other one no longer holds, in this order.</summary>
    public IReadOnlyList<ShapeFact> MissingFrom(ShapeFacts other)
    {
        var held = other.Values.ToHashSet();
        return [.. Values.Where(fact => !held.Contains(fact))];
    }
}
