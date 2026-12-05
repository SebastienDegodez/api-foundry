namespace Foundry.Domain.Traffic;

/// <summary>
/// What a team space received, in arrival order: the exchanges and the counts of its reception report (E2.7). Raw
/// traffic never leaves it for a repository (§11 Données).
/// </summary>
public sealed class TrafficHistory(IEnumerable<ReceivedTraffic> receptions)
{
    private readonly ReceivedTraffic[] receptions = [.. receptions];

    public static TrafficHistory Empty() => new([]);

    /// <summary>The receptions a retention still keeps at that moment (§11 Données).</summary>
    public TrafficHistory KeptSince(DateTimeOffset oldest) => new(receptions.Where(reception => reception.KeptSince(oldest)));

    /// <summary>Its exchanges, in arrival order.</summary>
    public Exchanges Exchanges() => new(receptions.SelectMany(received => received.Reception.Exchanges.All));

    /// <summary>How many spans it ignored.</summary>
    public int IgnoredCount() => receptions.Sum(received => received.Reception.Ignored.Count);

    /// <summary>When it first received an export it still keeps, if ever.</summary>
    public DateTimeOffset? FirstReceivedAt() => receptions.Length == 0 ? null : receptions.Min(received => received.ReceivedAt);

    /// <summary>When it last received an export, if ever.</summary>
    public DateTimeOffset? LastReceivedAt() => receptions.Length == 0 ? null : receptions.Max(received => received.ReceivedAt);
}
