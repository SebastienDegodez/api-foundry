namespace Foundry.Domain.Catalogue;

/// <summary>
/// The contract / traffic divergences of an API at the pass of the catalogue (FR-102, NFR-02, EP-001-S10): when traffic
/// of it was counted in the window read, its divergences and when they were checked; none otherwise, which is no traffic
/// observed and never « 0 écart ». A dated fact, never a verdict nor a value of the traffic.
/// </summary>
public sealed record TrafficDivergences
{
    private TrafficDivergences(DivergenceCheck? check)
    {
        Check = check;
    }

    /// <summary>No traffic of the API counted in the window read.</summary>
    public static TrafficDivergences NotObserved { get; } = new((DivergenceCheck?)null);

    /// <summary>The divergences counted, checked at the start of the last hour of counts read.</summary>
    public DivergenceCheck? Check { get; }

    /// <summary>These divergences, checked at <paramref name="checkedAt"/>.</summary>
    public static TrafficDivergences Of(DivergenceCounts counts, DateTimeOffset checkedAt) => new(new DivergenceCheck(counts, checkedAt));

    /// <summary>Whether at least one divergence counted is not accepted.</summary>
    internal bool HasUnaccepted() => Check?.Counts.AnyUnaccepted() == true;
}
