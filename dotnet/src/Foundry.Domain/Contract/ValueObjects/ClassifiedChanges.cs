namespace Foundry.Domain.Contract;

/// <summary>The changes of a proposed contract a person reads (E1.14): the most severe first, then removed before added, in the order of the contract.</summary>
public sealed record ClassifiedChanges
{
    public ClassifiedChanges(IEnumerable<ClassifiedChange> values) =>
        Values = [.. values.OrderByDescending(classified => classified.Verdict).ThenBy(classified => classified.Change.Sign)];

    public IReadOnlyList<ClassifiedChange> Values { get; }

    /// <summary>The verdict of the worst change; unchanged when there is none.</summary>
    public Compatibility Compatibility =>
        Values.Count == 0 ? Compatibility.Unchanged : Compatibility.Of(Values.Max(classified => classified.Verdict));

    public bool Equals(ClassifiedChanges? other) => other is not null && Values.SequenceEqual(other.Values);

    public override int GetHashCode() => Values.Aggregate(0, (hash, classified) => HashCode.Combine(hash, classified));
}
