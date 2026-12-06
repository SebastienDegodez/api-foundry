namespace Foundry.Domain.Design;

/// <summary>
/// The coverage of the lifecycles of a contract in transitions (E3.5): covered on possible, and the declared
/// transitions no example describes, the ones left to describe, in file order.
/// </summary>
public sealed class LifecycleCoverage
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
}
