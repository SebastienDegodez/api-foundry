using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// A version written as dotted numbers (<c>2.3.0</c>), with an optional leading <c>v</c> and an optional pre-release
/// suffix (<c>2.3.0-rc1</c>): compared segment by segment as numbers, a missing segment read as 0, a pre-release under its
/// release.
/// </summary>
internal sealed class NumberedVersion
{
    private readonly IReadOnlyList<string> segments;
    private readonly bool preRelease;

    private NumberedVersion(IReadOnlyList<string> segments, bool preRelease)
    {
        this.segments = segments;
        this.preRelease = preRelease;
    }

    /// <summary>The version as numbers; none when it is not written as dotted numbers.</summary>
    internal static NumberedVersion? Of(ApiVersion version)
    {
        var text = version.Value.StartsWith('v') ? version.Value[1..] : version.Value;
        var suffix = text.IndexOf('-', StringComparison.Ordinal);
        var segments = (suffix < 0 ? text : text[..suffix]).Split('.');
        return segments.All(IsNumber) && suffix != text.Length - 1 ? new NumberedVersion(segments, suffix >= 0) : null;
    }

    /// <summary>Above zero when this version comes after the other one, below zero when before, zero when they are equal.</summary>
    internal int CompareTo(NumberedVersion other)
    {
        var differing = Enumerable.Range(0, Math.Max(segments.Count, other.segments.Count))
            .Select(index => Compare(SegmentAt(index), other.SegmentAt(index)))
            .FirstOrDefault(order => order != 0);
        return differing != 0 ? differing : other.preRelease.CompareTo(preRelease);
    }

    private static bool IsNumber(string segment) => segment.Length > 0 && segment.All(char.IsAsciiDigit);

    /// <summary>The segment without its leading zeros; a missing one is 0, written empty.</summary>
    private string SegmentAt(int index) => index < segments.Count ? segments[index].TrimStart('0') : string.Empty;

    /// <summary>Two numbers of any length: the longer is the larger, else the first digit that differs.</summary>
    private static int Compare(string number, string other) =>
        number.Length != other.Length ? number.Length.CompareTo(other.Length) : string.CompareOrdinal(number, other);
}
