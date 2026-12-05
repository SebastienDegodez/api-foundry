namespace Foundry.Domain.Contract;

/// <summary>The facts of a contract's shape, each once, in the order of the contract (E1.14).</summary>
public sealed record ShapeFacts
{
    public ShapeFacts(IEnumerable<ShapeFact> values) => Values = [.. values.Distinct()];

    public IReadOnlyList<ShapeFact> Values { get; }

    public bool Equals(ShapeFacts? other) => other is not null && Values.SequenceEqual(other.Values);

    public override int GetHashCode() => Values.Aggregate(0, (hash, fact) => HashCode.Combine(hash, fact));

    /// <summary>The facts of this shape the other one no longer holds, in this order.</summary>
    public IReadOnlyList<ShapeFact> MissingFrom(ShapeFacts other)
    {
        var held = other.Values.ToHashSet();
        return [.. Values.Where(fact => !held.Contains(fact))];
    }
}
