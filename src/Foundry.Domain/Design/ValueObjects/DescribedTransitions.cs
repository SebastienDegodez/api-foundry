using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The transitions the examples of one lifecycle describe, in the order they were found, each pair of states once: the
/// first operation found makes it (E3.5).
/// </summary>
public sealed record DescribedTransitions
{
    public DescribedTransitions(IEnumerable<DescribedTransition> transitions)
    {
        Transitions = transitions.DistinctBy(described => described.Transition).ToValueList();
    }

    public ValueList<DescribedTransition> Transitions { get; }

    /// <summary>Those that leave that state, in order.</summary>
    internal IReadOnlyList<DescribedTransition> Leaving(string state) =>
        Transitions.Where(described => described.Transition.From == state).ToList();

    /// <summary>The pairs of states they describe.</summary>
    internal IReadOnlyList<StateTransition> Pairs() => Transitions.Select(described => described.Transition).ToList();
}
