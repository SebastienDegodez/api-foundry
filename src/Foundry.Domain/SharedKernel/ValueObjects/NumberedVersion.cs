namespace Foundry.Domain.SharedKernel;

/// <summary>
/// A version written as dotted numbers (<c>2.3.0</c>), with an optional leading <c>v</c> and an optional pre-release
/// suffix (<c>2.3.0-rc1</c>): compared segment by segment as numbers (<see cref="VersionSegments"/>), a pre-release under
/// its release. Shared kernel: the catalogue ranks the versions of an API with it, the delivered examples tell a later version
/// with it.
/// </summary>
internal sealed class NumberedVersion
{
    private readonly VersionSegments segments;
    private readonly bool preRelease;

    private NumberedVersion(VersionSegments segments, bool preRelease)
    {
        this.segments = segments;
        this.preRelease = preRelease;
    }

    /// <summary>The order of the numbers, the lowest first.</summary>
    internal static IComparer<NumberedVersion> Ascending { get; } = Comparer<NumberedVersion>.Create((one, other) => one.CompareTo(other));

    /// <summary>Whether the numbers of <paramref name="one"/> come before those of <paramref name="other"/>; not when one of them is not written as numbers.</summary>
    internal static bool Precedes(ApiVersion one, ApiVersion other) => Of(one) is { } lower && Of(other) is { } higher && lower.CompareTo(higher) < 0;

    /// <summary>The version as numbers; none when it is not written as dotted numbers.</summary>
    internal static NumberedVersion? Of(ApiVersion version)
    {
        var text = Unprefixed(version.Value);
        var suffix = text.IndexOf('-', StringComparison.Ordinal);
        var segments = VersionSegments.Of(suffix < 0 ? text : text[..suffix]);
        return segments is not null && suffix != text.Length - 1 ? new NumberedVersion(segments, suffix >= 0) : null;
    }

    /// <summary>Above zero when this version comes after the other one, below zero when before, zero when they are equal.</summary>
    internal int CompareTo(NumberedVersion other)
    {
        var differing = segments.CompareTo(other.segments);
        return differing != 0 ? differing : other.preRelease.CompareTo(preRelease);
    }

    /// <summary>The version without its optional leading <c>v</c>.</summary>
    private static string Unprefixed(string text) => text.StartsWith('v') ? text[1..] : text;
}
