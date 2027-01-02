namespace Foundry.Domain.Design;

/// <summary>
/// The traffic counts of each API in each hour of reception (FR-102, FR-103): the counts of an hour leave together once
/// that whole hour has left the team's retention. An hour of an API with nothing counted is not kept.
/// </summary>
public sealed class HourlyCounts
{
    private readonly Dictionary<ApiHour, ApiTrafficCounts> hours;

    private HourlyCounts(Dictionary<ApiHour, ApiTrafficCounts> hours)
    {
        this.hours = hours;
    }

    public static HourlyCounts None() => new([]);

    /// <summary>These counts by API and hour, the counts of one API and hour given twice added up.</summary>
    public static HourlyCounts Of(IEnumerable<KeyValuePair<ApiHour, ApiTrafficCounts>> hours) => new(Added([], hours));

    /// <summary>These counts and those of another together.</summary>
    internal HourlyCounts Plus(HourlyCounts other) => new(Added(new Dictionary<ApiHour, ApiTrafficCounts>(hours), other.hours));

    /// <summary>The hours still kept when the oldest reception kept is that one.</summary>
    internal HourlyCounts KeptSince(DateTimeOffset oldestKept) => new(hours.Where(hour => hour.Key.KeptSince(oldestKept)).ToDictionary());

    /// <summary>Whether nothing is counted.</summary>
    public bool IsEmpty() => hours.Count == 0;

    /// <summary>That sum by API and the counts of each API, its hours added up.</summary>
    internal CountsByApi AddTo(CountsByApi sum) => hours.Aggregate(sum, (total, hour) => hour.Key.AddTo(total, hour.Value));

    internal void RecordTo(IReplicaTrafficCountsRecording recording)
    {
        foreach (var (hour, counts) in hours)
        {
            counts.RecordTo(recording.Hour(hour));
        }
    }

    private static Dictionary<ApiHour, ApiTrafficCounts> Added(
        Dictionary<ApiHour, ApiTrafficCounts> sum, IEnumerable<KeyValuePair<ApiHour, ApiTrafficCounts>> more)
    {
        foreach (var (hour, counts) in more.Where(hour => !hour.Value.IsEmpty()))
        {
            sum[hour] = sum.TryGetValue(hour, out var known) ? known.Plus(counts) : counts;
        }

        return sum;
    }
}
