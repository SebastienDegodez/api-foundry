namespace Foundry.Domain.Design;

/// <summary>Where a lifecycle starts and the transitions its examples describe (E3.5).</summary>
public sealed record LifecycleGraph(LifecycleStarts Starts, DescribedTransitions Transitions)
{
    /// <summary>Its paths, found within the bounds of <see cref="PathSearch"/>.</summary>
    internal LifecyclePaths Paths() => new PathSearch(Transitions).From(Starts);
}
