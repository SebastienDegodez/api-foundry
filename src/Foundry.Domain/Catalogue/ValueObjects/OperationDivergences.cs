using System.Collections;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The contract / traffic divergences of an API, operation by operation (FR-102, EP-001-S24): one count per operation the
/// counts found divergent, none for an operation without divergence.
/// </summary>
public sealed class OperationDivergences : IEnumerable<OperationDivergence>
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
}
