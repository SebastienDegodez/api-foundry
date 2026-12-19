using System.Collections;
using Foundry.Domain.SharedKernel;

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
    public static ChangedOperations Unclassified => new([], true);

    /// <summary>Whether the algorithm could not compare the two texts.</summary>
    public bool Unavailable { get; }

    public static ChangedOperations Of(IEnumerable<ChangedOperation> operations) => new(operations, false);

    /// <summary>
    /// The changes of a comparison, as <c>diff.classifier v1</c> classified them, grouped by operation, each operation named
    /// by its <c>operationId</c> in the first of <paramref name="named"/> that gives one (the proposed contract, then the
    /// contract in force); <see cref="Unclassified"/> when it could not compare the two texts, the changes then not read.
    /// </summary>
    public static ChangedOperations ClassifiedBy(
        Classification classification,
        Func<IEnumerable<ComparedChange>> changes,
        IReadOnlyList<NamedOperation> named) =>
        classification.IsMade()
            ? Of(changes().GroupBy(change => change.Operation).Select(operation => GroupOf(operation, named)))
            : Unclassified;

    private static ChangedOperation GroupOf(IGrouping<OperationKey, ComparedChange> operation, IReadOnlyList<NamedOperation> named) => new(
        new OperationName(operation.Key, IdOf(operation.Key, named)),
        new OperationChanges(operation.Select(change => change.Change)));

    /// <summary>The <c>operationId</c> of this operation, the first the contracts give; none when they give none.</summary>
    private static OperationId? IdOf(OperationKey operation, IReadOnlyList<NamedOperation> named) =>
        named.FirstOrDefault(identified => identified.Key == operation && identified.Id is not null) is { Id: { } id }
            ? id
            : null;

    /// <summary>The operations the version proposed removes, by their key; none when the algorithm could not compare.</summary>
    public IReadOnlySet<OperationKey> Removed() => operations.Where(operation => operation.IsRemoved()).Select(operation => operation.Key()).ToHashSet();

    /// <summary>
    /// The operations the version proposed changes and keeps, by their key, in their order (FR-302): those a replay
    /// samples.
    /// </summary>
    public IReadOnlyList<OperationKey> Touched() => [.. operations.Where(operation => !operation.IsRemoved()).Select(operation => operation.Key())];

    /// <summary>The operations of which a change breaks a consumer (Q2 of FR-303).</summary>
    public IEnumerable<ChangedOperation> ThatBreak() => operations.Where(operation => operation.Breaks());

    /// <summary>How many changes break a consumer.</summary>
    public int Breaking() => operations.Sum(operation => operation.Breaking());

    public IEnumerator<ChangedOperation> GetEnumerator() => operations.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
