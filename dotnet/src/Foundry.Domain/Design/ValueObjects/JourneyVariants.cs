namespace Foundry.Domain.Design;

/// <summary>The other sequences of a journey, most sessions first, then the first observed.</summary>
public sealed class JourneyVariants
{
    public JourneyVariants(IEnumerable<ObservedSequence> variants) => Variants = [.. variants];

    public IReadOnlyList<ObservedSequence> Variants { get; }
}
