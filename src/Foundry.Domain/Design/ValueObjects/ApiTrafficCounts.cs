namespace Foundry.Domain.Design;

/// <summary>
/// The traffic counts of an API (FR-102, FR-103, NFR-02): the calls of each of its operations, of each body field an
/// operation declares that appears in them, and of each of its divergences; names and numbers only, never a value. Two
/// counts add up.
/// </summary>
public sealed class ApiTrafficCounts
{
    private readonly Dictionary<ICountedTraffic, CallCount> counts;

    private ApiTrafficCounts(Dictionary<ICountedTraffic, CallCount> counts)
    {
        this.counts = counts;
    }

    public static ApiTrafficCounts None() => new([]);

    /// <summary>These counts, each counted once: a counted thing given twice adds up.</summary>
    public static ApiTrafficCounts Of(IEnumerable<KeyValuePair<ICountedTraffic, CallCount>> counts) => new(Added([], counts));

    /// <summary>Whether nothing is counted.</summary>
    public bool IsEmpty() => counts.Count == 0;

    /// <summary>These counts and those of another together.</summary>
    public ApiTrafficCounts Plus(ApiTrafficCounts other) => new(Added(new Dictionary<ICountedTraffic, CallCount>(counts), other.counts));

    /// <summary>Tells the recording each thing counted and its calls.</summary>
    public void RecordTo(ITrafficCountsRecording recording)
    {
        foreach (var (counted, calls) in counts)
        {
            counted.RecordTo(recording, calls);
        }
    }

    private static Dictionary<ICountedTraffic, CallCount> Added(
        Dictionary<ICountedTraffic, CallCount> sum, IEnumerable<KeyValuePair<ICountedTraffic, CallCount>> more)
    {
        foreach (var (counted, calls) in more)
        {
            sum[counted] = sum.TryGetValue(counted, out var known) ? known.Plus(calls) : calls;
        }

        return sum;
    }
}
