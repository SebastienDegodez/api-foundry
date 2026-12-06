using System.Globalization;
using System.Text.RegularExpressions;

namespace Foundry.Domain.Design;

/// <summary>
/// Two scalar values as an example writes them: the same text, or the same number however written (<c>42.5</c> and
/// <c>42.50</c>), each written as a JSON number is: a text no JSON number writes (<c>007</c>, <c>+7</c>, <c>7.</c>,
/// <c> 7</c>) is a text, the same only when written the same, so that a code or a postal code is never read as a number.
/// </summary>
internal static partial class ScalarText
{
    internal static bool Same(string expected, string? answered) =>
        answered is not null && (expected == answered || SameNumber(Number(expected), Number(answered)));

    private static bool SameNumber(decimal? left, decimal? right) => left is not null && left == right;

    /// <summary>The JSON number the text writes, as a <see cref="decimal"/>; none for another text or a number out of its range.</summary>
    private static decimal? Number(string text) =>
        JsonNumber().IsMatch(text) && decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var number)
            ? number
            : null;

    [GeneratedRegex("^-?(?>0|[1-9][0-9]*)(?>\\.[0-9]+)?(?>[eE][+-]?[0-9]+)?\\z")]
    private static partial Regex JsonNumber();
}
