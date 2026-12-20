namespace Foundry.Domain.Catalogue;

/// <summary>
/// The contract / traffic divergences of an API at the pass of the catalogue (FR-102, NFR-02, EP-001-S10): when traffic
/// of it was counted in the window read, its divergences and when they were checked; none otherwise, which is no traffic
/// observed and never « 0 écart ». A dated fact, never a verdict nor a value of the traffic. Beside them, the same
/// divergences operation by operation (EP-001-S24).
/// </summary>
public sealed record TrafficDivergences
{
    private TrafficDivergences(DivergenceCheck? check, OperationDivergences operations)
    {
        Check = check;
        Operations = operations;
    }

    /// <summary>No traffic of the API counted in the window read.</summary>
    public static TrafficDivergences NotObserved { get; } = new(null, OperationDivergences.None);

    /// <summary>The divergences counted, checked at the start of the last hour of counts read.</summary>
    public DivergenceCheck? Check { get; }

    /// <summary>The divergences counted of each operation that has one; none when no traffic was observed (EP-001-S24).</summary>
    public OperationDivergences Operations { get; }

    /// <summary>These divergences, checked at <paramref name="checkedAt"/>.</summary>
    public static TrafficDivergences Of(DivergenceCounts counts, DateTimeOffset checkedAt) => Of(counts, checkedAt, OperationDivergences.None);

    /// <summary>These divergences, checked at <paramref name="checkedAt"/>, and those of each operation (EP-001-S24).</summary>
    public static TrafficDivergences Of(DivergenceCounts counts, DateTimeOffset checkedAt, OperationDivergences operations) =>
        new(new DivergenceCheck(counts, checkedAt), operations);

    /// <summary>Whether at least one divergence counted is not accepted.</summary>
    internal bool HasUnaccepted() => Check?.AnyUnaccepted() == true;

    /// <summary>When the divergences were checked; none when no traffic was observed.</summary>
    internal DateTimeOffset? CheckedAt() => Check?.CheckedAt;
}
