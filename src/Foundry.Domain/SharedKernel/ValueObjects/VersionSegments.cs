namespace Foundry.Domain.SharedKernel;

/// <summary>The numbers of a dotted version (<c>2.3.0</c>), in order: compared one by one, a missing one read as 0.</summary>
internal sealed class VersionSegments
{
    private readonly IReadOnlyList<VersionSegment> segments;

    private VersionSegments(IReadOnlyList<VersionSegment> segments)
    {
        this.segments = segments;
    }

    /// <summary>The numbers of this dotted text; none when one of them is not a number.</summary>
    internal static VersionSegments? Of(string dotted)
    {
        var written = dotted.Split('.');
        IReadOnlyList<VersionSegment> segments = [.. written.Select(VersionSegment.Of).OfType<VersionSegment>()];
        return segments.Count == written.Length ? new VersionSegments(segments) : null;
    }

    /// <summary>Above zero when these numbers come after the other ones, below zero when before, zero when they are equal.</summary>
    internal int CompareTo(VersionSegments other) =>
        Enumerable.Range(0, Math.Max(segments.Count, other.segments.Count))
            .Select(index => At(index).CompareTo(other.At(index)))
            .FirstOrDefault(order => order != 0);

    private VersionSegment At(int index) => index < segments.Count ? segments[index] : VersionSegment.Zero;
}
