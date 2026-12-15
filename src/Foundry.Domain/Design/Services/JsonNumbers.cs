using System.Text.RegularExpressions;

namespace Foundry.Domain.Design;

/// <summary>
/// The texts of a dispatch rule that are JSON numbers (RFC 8259: no leading zero, so each one is also a JS number literal),
/// and those Microcks reads back as the same text (#626): a whole number without exponent. Jackson's <c>asText()</c>, which
/// <c>JSON_BODY</c> compares, writes <c>0.00</c> as <c>0.0</c>, <c>1e2</c> as <c>100.0</c> and <c>-0</c> as <c>0</c>; JS's
/// <c>String()</c> writes <c>0.00</c> as <c>0</c>.
/// </summary>
internal static partial class JsonNumbers
{
    internal static bool IsNumber(string text) => NumberPattern().IsMatch(text);

    /// <summary>Whether Microcks compares the text as it is: not a number, or a whole number written as Jackson writes it.</summary>
    internal static bool ReadBackAsWritten(string text) => !IsNumber(text) || IntegerPattern().IsMatch(text);

    [GeneratedRegex(@"\A-?(0|[1-9][0-9]*)(\.[0-9]+)?([eE][+-]?[0-9]+)?\z", RegexOptions.CultureInvariant)]
    private static partial Regex NumberPattern();

    [GeneratedRegex(@"\A(0|-?[1-9][0-9]*)\z", RegexOptions.CultureInvariant)]
    private static partial Regex IntegerPattern();
}
