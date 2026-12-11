using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The traffic counts of each API in each hour of reception (FR-102, FR-103): the counts of an hour leave together once
/// that whole hour has left the team's retention (Q2). An hour of an API with nothing counted is not kept.
/// </summary>
public sealed class SliceCounts
{
    private readonly Dictionary<ApiSlice, OperationCounts> slices;

    private SliceCounts(Dictionary<ApiSlice, OperationCounts> slices)
    {
        this.slices = slices;
    }

    public static SliceCounts None() => new([]);

    /// <summary>These counts by API and hour, the counts of one API and hour given twice added up.</summary>
    public static SliceCounts Of(IEnumerable<KeyValuePair<ApiSlice, OperationCounts>> slices) => new(Added([], slices));

    /// <summary>Each API and hour with its counts.</summary>
    public IReadOnlyList<KeyValuePair<ApiSlice, OperationCounts>> Entries() => [.. slices];

    /// <summary>These counts and those of another together.</summary>
    internal SliceCounts Plus(SliceCounts other) =>
        new(Added(new Dictionary<ApiSlice, OperationCounts>(slices), other.slices));

    /// <summary>The hours still kept when the oldest reception kept is that one.</summary>
    internal SliceCounts KeptSince(DateTimeOffset oldestKept) =>
        new(slices.Where(slice => slice.Key.Slice.KeptSince(oldestKept)).ToDictionary());

    internal bool Any() => slices.Count != 0;

    /// <summary>The counts of each API, its hours added up.</summary>
    internal IEnumerable<KeyValuePair<ApiIdentity, OperationCounts>> ByApi() =>
        slices.Select(slice => KeyValuePair.Create(slice.Key.Api, slice.Value));

    private static Dictionary<ApiSlice, OperationCounts> Added(
        Dictionary<ApiSlice, OperationCounts> sum, IEnumerable<KeyValuePair<ApiSlice, OperationCounts>> more)
    {
        foreach (var (slice, counts) in more.Where(slice => !slice.Value.IsEmpty()))
        {
            sum[slice] = sum.TryGetValue(slice, out var known) ? known.Plus(counts) : counts;
        }

        return sum;
    }
}
