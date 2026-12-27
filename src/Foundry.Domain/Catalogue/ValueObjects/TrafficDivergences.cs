namespace Foundry.Domain.Catalogue;

/// <summary>
/// The contract / traffic divergences of an API at the pass of the catalogue (FR-102, NFR-02, EP-001-S10): when traffic
/// of it was counted in the window read, its divergences and when they were checked; none otherwise, which is no traffic
/// observed and never « 0 écart ». A dated fact, never a verdict nor a value of the traffic. Beside them, the same
/// divergences operation by operation (EP-001-S24), and those no team accepted, each dated by the hour the pass first saw
/// it (EP-001-S21).
/// </summary>
public sealed record TrafficDivergences
{
    private TrafficDivergences(DivergenceReading reading, DivergenceDetail detail)
    {
        Reading = reading;
        Detail = detail;
    }

    /// <summary>No traffic of the API counted in the window read.</summary>
    public static TrafficDivergences NotObserved { get; } = new(new DivergenceReading(null, Whole: true), DivergenceDetail.None);

    /// <summary>The divergences counted, and whether everything they are counted from could be read.</summary>
    public DivergenceReading Reading { get; }

    /// <summary>The divergences counted, checked at the start of the last hour of counts read.</summary>
    public DivergenceCheck? Check => Reading.Check;

    /// <summary>The divergences counted of each operation that has one, and those no team accepted; none when no traffic was observed.</summary>
    public DivergenceDetail Detail { get; }

    /// <summary>The divergences counted of each operation that has one; none when no traffic was observed (EP-001-S24).</summary>
    public OperationDivergences Operations => Detail.Operations;

    /// <summary>The divergences no team accepted, dated by the hour the pass first saw each; none when no traffic was observed (EP-001-S21).</summary>
    public SeenDivergences Seen => Detail.Seen;

    /// <summary>These divergences, checked at <paramref name="checkedAt"/>.</summary>
    public static TrafficDivergences Of(DivergenceCounts counts, DateTimeOffset checkedAt) => Of(counts, checkedAt, OperationDivergences.None);

    /// <summary>These divergences, checked at <paramref name="checkedAt"/>, and those of each operation (EP-001-S24).</summary>
    public static TrafficDivergences Of(DivergenceCounts counts, DateTimeOffset checkedAt, OperationDivergences operations) =>
        new(new DivergenceReading(new DivergenceCheck(counts, checkedAt), Whole: true), DivergenceDetail.None with { Operations = operations });

    /// <summary>The same divergences, with these divergences no team accepted, as the pass saw them (EP-001-S21).</summary>
    public TrafficDivergences Seeing(SeenDivergences seen) => new(Reading, Detail with { Seen = seen });

    /// <summary>The same divergences, or the same absence of traffic, some count or some decision of a team left unread.</summary>
    public TrafficDivergences ReadInPart() => new(Reading with { Whole = false }, Detail);

    /// <summary>Whether at least one divergence counted is not accepted.</summary>
    internal bool HasUnaccepted() => Check?.AnyUnaccepted() == true;

    /// <summary>When the divergences were checked; none when no traffic was observed.</summary>
    internal DateTimeOffset? CheckedAt() => Check?.CheckedAt;
}
