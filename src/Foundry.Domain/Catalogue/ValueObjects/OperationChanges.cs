using System.Collections;

namespace Foundry.Domain.Catalogue;

/// <summary>The changes of one operation, first-class collection, in the order of <c>diff.classifier v1</c> (FR-301).</summary>
public sealed class OperationChanges : IEnumerable<OperationChange>
{
    private readonly IReadOnlyList<OperationChange> changes;

    public OperationChanges(IEnumerable<OperationChange> changes)
    {
        this.changes = [.. changes];
    }

    /// <summary>How many of them break a consumer.</summary>
    public int Breaking() => changes.Count(change => change.Judgement.IsBreaking());

    public IEnumerator<OperationChange> GetEnumerator() => changes.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
