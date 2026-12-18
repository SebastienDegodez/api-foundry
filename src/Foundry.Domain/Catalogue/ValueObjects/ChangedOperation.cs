using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>An operation a proposed version changes, with its changes (FR-301).</summary>
public sealed record ChangedOperation(OperationName Name, OperationChanges Changes)
{
    /// <summary>How many of its changes break a consumer.</summary>
    public int Breaking() => Changes.Breaking();

    /// <summary>Whether one of its changes breaks a consumer (Q2 of FR-303).</summary>
    public bool Breaks() => Breaking() > 0;

    /// <summary>Its verb and path, as <c>diff.classifier v1</c> names it.</summary>
    public OperationKey Key() => Name.Key;

    /// <summary>It, as a notice names it, with the services seen calling it in the traffic of the version in force (FR-303).</summary>
    public NoticedOperation CalledBy(OperationConsumers consumers) => new(Name, consumers.CallersOf(Key()));
    /// <summary>Its changes that break a consumer, each with the operation it changes, in their order.</summary>
    internal IEnumerable<NamedChange> BreakingChanges() =>
        Changes.Where(change => change.IsBreaking()).Select(change => new NamedChange(Name, change));

    /// <summary>Whether the version proposed removes it.</summary>
    public bool IsRemoved() => Changes.Any(change => change.RemovesItsOperation());
}
