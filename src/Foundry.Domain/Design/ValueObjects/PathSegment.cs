using System.Text;

namespace Foundry.Domain.Design;

/// <summary>
/// One segment of an observed path, between two <c>/</c> (E2.8): variable when it holds a digit and is not a version
/// (<c>C-1042</c>, <c>7f3a</c>, <c>42</c>, never <c>v1</c> nor <c>v2.1</c>); a word when it holds none (<c>orders</c>,
/// <c>order-lines</c>). Digits are Unicode decimal digits, read by code point (<c>\p{Nd}</c>).
/// </summary>
public sealed record PathSegment(string Text)
{
    internal bool Variable() => HoldsDigit() && !Version();

    internal bool Word() => Text.Length != 0 && !HoldsDigit();

    /// <summary>Its text percent-decoded, leniently.</summary>
    internal string Decoded() => PercentDecoding.Segment(Text);

    private bool HoldsDigit() => Text.EnumerateRunes().Any(Rune.IsDigit);

    /// <summary>The expression <c>[vV]\p{Nd}+(\.\p{Nd}+)*</c>, whole.</summary>
    private bool Version() =>
        Text.Length > 1 && Text[0] is 'v' or 'V'
        && Text[1..].Split('.').All(part => part.Length > 0 && part.EnumerateRunes().All(Rune.IsDigit));
}
