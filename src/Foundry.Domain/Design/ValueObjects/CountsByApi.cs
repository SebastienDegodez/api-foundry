using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>The traffic counts of each API, its hours and replicas added up (FR-102, FR-103).</summary>
public sealed class CountsByApi
{
    private readonly Dictionary<ApiIdentity, ApiTrafficCounts> apis;

    private CountsByApi(Dictionary<ApiIdentity, ApiTrafficCounts> apis)
    {
        this.apis = apis;
    }

    public static CountsByApi None() => new([]);

    /// <summary>These counts and those of that API added to its own.</summary>
    internal CountsByApi Plus(ApiIdentity api, ApiTrafficCounts counts)
    {
        var sum = new Dictionary<ApiIdentity, ApiTrafficCounts>(apis);
        sum[api] = sum.TryGetValue(api, out var known) ? known.Plus(counts) : counts;
        return new CountsByApi(sum);
    }

    internal void RecordTo(ITrafficSumRecording recording)
    {
        foreach (var (api, counts) in apis)
        {
            counts.RecordTo(recording.Api(api));
        }
    }
}
