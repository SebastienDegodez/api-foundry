using System.Collections;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The changes of a comparison grouped by operation, first-class collection (FR-301); none, and marked unavailable, when
/// <c>diff.classifier v1</c> could not compare the two texts: never guessed. An operation of an Events API is one side of a channel, one of a GraphQL API may be a type its operations use.
/// </summary>
public sealed class ChangedOperations : IEnumerable<ChangedOperation>
{
    /// <summary>The most names kept of the operations that lead to the types that change: many times those of the largest schemas published, few enough for the catalogue to be written and read.</summary>
    internal const int MostNames = 100_000;

    /// <summary>The most characters of these names.</summary>
    internal const int MostCharacters = 2_000_000;

    private readonly IReadOnlyList<ChangedOperation> operations;
    private readonly ComparisonReach reach;

    private ChangedOperations(IEnumerable<ChangedOperation> operations, ComparisonReach reach)
    {
        this.operations = [.. operations];
        this.reach = reach;
    }

    /// <summary>The algorithm could not compare the two texts.</summary>
    public static ChangedOperations Unclassified => new([], ComparisonReach.Nowhere);

    /// <summary>Whether the algorithm could not compare the two texts.</summary>
    public bool Unavailable => reach.Unavailable;

    /// <summary>What the algorithm did not compare, though it compared the two texts.</summary>
    public UncomparedPlaces NotCompared => reach.NotCompared;

    public static ChangedOperations Of(IEnumerable<ChangedOperation> operations) => new(operations, ComparisonReach.Whole);

    /// <summary>The same changes, these places not compared; as they are when the two texts were not compared at all.</summary>
    public ChangedOperations Beside(UncomparedPlaces places) => Unavailable ? this : new(operations, new ComparisonReach(false, places));

    /// <summary>Whether it says nothing: no change, and nothing left uncompared.</summary>
    public bool AreSilent() => !Unavailable && operations.Count == 0 && NotCompared.AreNone();

    /// <summary>
    /// The changes of a comparison, as <c>diff.classifier v1</c> classified them, grouped by operation, each operation named
    /// by its <c>operationId</c> in the first of <paramref name="named"/> that gives one (the proposed contract, then the
    /// contract in force; the other way round for an Events API, which teams know by the version in force); <see cref="Unclassified"/> when it could not compare the two texts, the changes then not read,
    /// or when more names would come with the changes than the catalogue keeps (<see cref="MostNames"/>, <see cref="MostCharacters"/>).
    /// </summary>
    public static ChangedOperations ClassifiedBy(
        Classification classification,
        Func<IEnumerable<ComparedChange>> changes,
        IReadOnlyList<NamedOperation> named) =>
        classification.IsMade() && AreKept(named)
            ? GroupedOf(changes(), named.ToLookup(identified => identified.Key, identified => identified.Id))
            : Unclassified;

    private static bool AreKept(IReadOnlyList<NamedOperation> named)
    {
        IReadOnlyList<ValueList<string>> others = [.. named.Select(identified => identified.Id).OfType<OperationId>().Select(id => id.Others)];
        return others.Sum(names => (long)names.Count) <= MostNames && others.Sum(names => names.Sum(name => (long)name.Length)) <= MostCharacters;
    }

    private static ChangedOperations GroupedOf(IEnumerable<ComparedChange> changes, ILookup<OperationKey, OperationId?> named) =>
        Of(changes.GroupBy(change => change.Operation).Select(operation => GroupOf(operation, named)));

    private static ChangedOperation GroupOf(IGrouping<OperationKey, ComparedChange> operation, ILookup<OperationKey, OperationId?> named) => new(
        new OperationName(operation.Key, IdOf(operation.Key, named)),
        new OperationChanges(operation.Select(change => change.Change)));

    /// <summary>
    /// The <c>operationId</c> of this operation, the first the contracts give; none when they give none. The side of a channel keeps every
    /// name: several operations may be on it, and the two contracts may name them otherwise.
    /// </summary>
    private static OperationId? IdOf(OperationKey operation, ILookup<OperationKey, OperationId?> named)
    {
        List<OperationId> ids = [.. named[operation].OfType<OperationId>().Distinct()];
        return ChannelSide.Of(operation) is not null && ids.Count > 1
            ? ids[0] with { Others = [.. ids.Skip(1).Select(id => id.Text)] }
            : ids.FirstOrDefault();
    }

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
