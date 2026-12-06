using System.Text;
using System.Text.RegularExpressions;

namespace Foundry.Domain.Design;

/// <summary>
/// The percent-decoding of what a call observed (E2.3), lenient: observed traffic is what it is, so a sequence that is
/// not a valid escape (<c>%zz</c>, a trailing <c>%</c>, <c>50%</c>) or that does not decode as UTF-8 is kept as written,
/// never refused. In a path <c>+</c> is itself; in a query it is a space, as forms send it (<c>%2B</c> stays a plus).
/// </summary>
internal static partial class PercentDecoding
{
    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    /// <summary>A path segment: <c>Tarte%20aux%20pommes</c> reads <c>Tarte aux pommes</c>.</summary>
    internal static string Segment(string text) => Decoded(text);

    /// <summary>A query name or value: <c>size=S+M</c> reads <c>S M</c>.</summary>
    internal static string Query(string text) => Decoded(text.Replace('+', ' '));

    private static string Decoded(string text) => Escapes().Replace(text, escapes => Utf8(escapes.Value));

    /// <summary>A run of escapes decoded as UTF-8, refusing malformed input as Java's <c>CodingErrorAction.REPORT</c>.</summary>
    private static string Utf8(string escapes)
    {
        byte[] bytes = Convert.FromHexString(escapes.Replace("%", "", StringComparison.Ordinal));
        try
        {
            return StrictUtf8.GetString(bytes);
        }
        catch (DecoderFallbackException)
        {
            return escapes;
        }
    }

    [GeneratedRegex("(?:%[0-9A-Fa-f]{2})+", RegexOptions.CultureInvariant)]
    private static partial Regex Escapes();
}
