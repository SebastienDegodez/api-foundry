using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The traffic counts of every replica of a team space added up (FR-102, FR-103): since when the oldest of them counts,
/// none without any, and the counts of each API, its hours and replicas together.
/// </summary>
public sealed class TrafficSum
{
    private readonly DateTimeOffset? since;
    private readonly Dictionary<ApiIdentity, OperationCounts> apis;

    private TrafficSum(DateTimeOffset? since, Dictionary<ApiIdentity, OperationCounts> apis)
    {
        this.since = since;
        this.apis = apis;
    }

    public static TrafficSum None() => new(null, []);

    /// <summary>Since when the counts added up count: the start of the oldest replica among them; none without any.</summary>
    public DateTimeOffset? CountingSince() => since;

    /// <summary>Each API and its counts.</summary>
    public IReadOnlyList<KeyValuePair<ApiIdentity, OperationCounts>> Apis() => [.. apis];

    /// <summary>This sum and the counts of a replica that counts since then.</summary>
    internal TrafficSum Plus(DateTimeOffset counting, SliceCounts counted)
    {
        var sum = new Dictionary<ApiIdentity, OperationCounts>(apis);
        foreach (var (api, counts) in counted.ByApi())
        {
            sum[api] = sum.TryGetValue(api, out var known) ? known.Plus(counts) : counts;
        }

        return new TrafficSum(Earliest(counting), sum);
    }

    private DateTimeOffset Earliest(DateTimeOffset counting) => since is { } known && known < counting ? known : counting;
}
