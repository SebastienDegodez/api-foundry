using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The traffic counts of each API, its hours and replicas added up, and the last hour of reception of each with something
/// counted (FR-102, FR-103, EP-001-S10).
/// </summary>
public sealed class CountsByApi
{
    private readonly Dictionary<ApiIdentity, ApiTrafficCounts> apis;
    private readonly Dictionary<ApiIdentity, CountedHour> lastHours;

    private CountsByApi(Dictionary<ApiIdentity, ApiTrafficCounts> apis, Dictionary<ApiIdentity, CountedHour> lastHours)
    {
        this.apis = apis;
        this.lastHours = lastHours;
    }

    public static CountsByApi None() => new([], []);

    /// <summary>These counts and those of that API in that hour added to its own, that hour its last when it is later.</summary>
    internal CountsByApi Plus(ApiHour hour, ApiTrafficCounts counts)
    {
        var sum = new Dictionary<ApiIdentity, ApiTrafficCounts>(apis);
        var last = new Dictionary<ApiIdentity, CountedHour>(lastHours);
        sum[hour.Api] = sum.TryGetValue(hour.Api, out var known) ? known.Plus(counts) : counts;
        last[hour.Api] = last.TryGetValue(hour.Api, out var latest) ? latest.Latest(hour.Hour) : hour.Hour;
        return new CountsByApi(sum, last);
    }

    internal void RecordTo(ITrafficSumRecording recording)
    {
        foreach (var (api, counts) in apis)
        {
            recording.LastHour(api, lastHours[api]);
            counts.RecordTo(recording.Api(api));
        }
    }
}
