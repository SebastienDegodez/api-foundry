namespace Foundry.Domain.Catalogue;

/// <summary>An operation a proposed version changes, with its changes (FR-301).</summary>
public sealed record ChangedOperation(OperationName Name, OperationChanges Changes)
{
    /// <summary>How many of its changes break a consumer.</summary>
    public int Breaking() => Changes.Breaking();

    /// <summary>Its changes that break a consumer, each with the operation it changes, in their order.</summary>
    internal IEnumerable<NamedChange> BreakingChanges() =>
        Changes.Where(change => change.IsBreaking()).Select(change => new NamedChange(Name, change));

    /// <summary>Whether the version proposed removes it.</summary>
    public bool IsRemoved() => Changes.Any(change => change.RemovesItsOperation());
}
