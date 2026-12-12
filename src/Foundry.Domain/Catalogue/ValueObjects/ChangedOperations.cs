using System.Collections;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The changes of a comparison grouped by operation, first-class collection (FR-301); none, and marked unavailable, when
/// <c>diff.classifier v1</c> could not compare the two texts: never guessed.
/// </summary>
public sealed class ChangedOperations : IEnumerable<ChangedOperation>
{
    private readonly IReadOnlyList<ChangedOperation> operations;

    private ChangedOperations(IEnumerable<ChangedOperation> operations, bool unavailable)
    {
        this.operations = [.. operations];
        Unavailable = unavailable;
    }

    /// <summary>The algorithm could not compare the two texts.</summary>
    public static ChangedOperations Unclassified { get; } = new([], true);

    /// <summary>Whether the algorithm could not compare the two texts.</summary>
    public bool Unavailable { get; }

    public static ChangedOperations Of(IEnumerable<ChangedOperation> operations) => new(operations, false);

    /// <summary>
    /// The changes of a comparison, as <c>diff.classifier v1</c> classified them: <see cref="Unclassified"/> when it could
    /// not compare the two texts, the changes then not read.
    /// </summary>
    public static ChangedOperations ClassifiedBy(Classification classification, Func<IEnumerable<ChangedOperation>> changes) =>
        classification.IsMade() ? Of(changes()) : Unclassified;

    /// <summary>How many changes break a consumer.</summary>
    public int Breaking() => operations.Sum(operation => operation.Breaking());

    public IEnumerator<ChangedOperation> GetEnumerator() => operations.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
