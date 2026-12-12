namespace Foundry.Domain.SharedKernel;

/// <summary>
/// One number of a dotted version, of any length and without its leading zeros (<c>010</c> reads <c>10</c>); a missing
/// one is 0, written empty.
/// </summary>
internal sealed class VersionSegment
{
    private readonly string digits;

    private VersionSegment(string digits)
    {
        this.digits = digits;
    }

    /// <summary>The segment a shorter version lacks: 0.</summary>
    internal static VersionSegment Zero { get; } = new(string.Empty);

    /// <summary>The segment written as this text; none when it is not a number.</summary>
    internal static VersionSegment? Of(string text) =>
        text.Length > 0 && text.All(char.IsAsciiDigit) ? new VersionSegment(text.TrimStart('0')) : null;

    /// <summary>Above zero when this number is the larger, below zero when the smaller: the longer is the larger, else the first digit that differs.</summary>
    internal int CompareTo(VersionSegment other) =>
        digits.Length != other.digits.Length ? digits.Length.CompareTo(other.digits.Length) : string.CompareOrdinal(digits, other.digits);
}
