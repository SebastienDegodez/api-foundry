using System.Collections;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The contract / traffic divergences of an API, operation by operation (FR-102, EP-001-S24): one count per operation the
/// counts found divergent, none for an operation without divergence. Two are equal when they hold the same counts, in the
/// same order.
/// </summary>
public sealed class OperationDivergences : IEnumerable<OperationDivergence>, IEquatable<OperationDivergences>
{
    private readonly IReadOnlyList<OperationDivergence> counted;

    private OperationDivergences(IReadOnlyList<OperationDivergence> counted)
    {
        this.counted = counted;
    }

    /// <summary>No operation counted.</summary>
    public static OperationDivergences None { get; } = new([]);

    /// <summary>These counts, one per operation.</summary>
    public static OperationDivergences Of(IEnumerable<OperationDivergence> counted) => new([.. counted]);

    /// <summary>The divergences of the operation of that key; none when the counts found none.</summary>
    public DivergenceCounts? Of(OperationKey operation) => counted.FirstOrDefault(divergence => divergence.Operation == operation)?.Counts;

    public IEnumerator<OperationDivergence> GetEnumerator() => counted.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public bool Equals(OperationDivergences? other) => other is not null && counted.SequenceEqual(other.counted);

    public override bool Equals(object? obj) => Equals(obj as OperationDivergences);

    public override int GetHashCode() => counted.Count;
}
