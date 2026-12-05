namespace Foundry.Domain.Design;

/// <summary>Whether a step's example is reused or designed, and the values it takes from the earlier steps.</summary>
public sealed record ExampleProvenance
{
    public ExampleProvenance(ExampleReuse reuse, IEnumerable<PropagatedValue> values)
    {
        Reuse = reuse;
        Values = [.. values];
    }

    public ExampleReuse Reuse { get; }

    public IReadOnlyList<PropagatedValue> Values { get; }

    public bool Equals(ExampleProvenance? other) =>
        other is not null && Reuse == other.Reuse && Values.SequenceEqual(other.Values);

    public override int GetHashCode() => Values.Aggregate(Reuse.GetHashCode(), HashCode.Combine);
}
