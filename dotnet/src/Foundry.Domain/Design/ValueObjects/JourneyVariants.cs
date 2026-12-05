namespace Foundry.Domain.Design;

/// <summary>The other sequences of a journey, most sessions first, then the first observed.</summary>
public sealed record JourneyVariants
{
    public JourneyVariants(IEnumerable<ObservedSequence> variants) => Variants = [.. variants];

    public IReadOnlyList<ObservedSequence> Variants { get; }

    public bool Equals(JourneyVariants? other) => other is not null && Variants.SequenceEqual(other.Variants);

    public override int GetHashCode() => Variants.Aggregate(0, HashCode.Combine);
}
