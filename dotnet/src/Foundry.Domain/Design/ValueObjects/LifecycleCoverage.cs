namespace Foundry.Domain.Design;

/// <summary>
/// The coverage of the lifecycles of a contract in transitions (E3.5): covered on possible, and the declared
/// transitions no example describes, the ones left to describe, in file order.
/// </summary>
public sealed record LifecycleCoverage
{
    public LifecycleCoverage(TransitionTally tally, IEnumerable<DeclaredTransition> missing)
    {
        Tally = tally;
        Missing = [.. missing];
    }

    public TransitionTally Tally { get; }

    public IReadOnlyList<DeclaredTransition> Missing { get; }

    internal static LifecycleCoverage None() => new(TransitionTally.None(), []);

    internal LifecycleCoverage Plus(LifecycleCoverage other) => new(Tally.Plus(other.Tally), Missing.Concat(other.Missing));

    public bool Equals(LifecycleCoverage? other) =>
        other is not null && Tally.Equals(other.Tally) && Missing.SequenceEqual(other.Missing);

    public override int GetHashCode() => Missing.Aggregate(Tally.GetHashCode(), HashCode.Combine);
}
