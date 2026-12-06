namespace Foundry.Domain.Design;

/// <summary>The lifecycle of a resource in a contract (E3.5, §8): its state field and what its examples describe.</summary>
public sealed record Lifecycle(StateField Field, LifecycleGraph Graph)
{
    /// <summary>
    /// Its coverage, with the declared transitions that belong to it: possible, the described and the declared pairs of
    /// states, each once; covered, the described ones; missing, the declared ones no example describes.
    /// </summary>
    internal LifecycleCoverage Coverage(IReadOnlyList<DeclaredTransition> declared)
    {
        var described = Graph.Transitions.Pairs();
        var missing = declared.Where(transition => !described.Contains(transition.Transition)).Distinct().ToList();
        return new LifecycleCoverage(new TransitionTally(described.Count, described.Count + missing.Count), missing);
    }
}
