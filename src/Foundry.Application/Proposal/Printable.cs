using System.Globalization;
using System.Text;

namespace Foundry.Application.Proposal;

/// <summary>
/// A text as a log line may hold it: every control character, line breaks included, written as its <c>\uXXXX</c> escape,
/// so that a value a caller chose never forges a line of its own.
/// </summary>
public static class Printable
{
    public static string Of(string? text) =>
        new StringBuilder().AppendJoin(string.Empty, (text ?? "null").Select(Written)).ToString();

    /// <summary>A control character (U+0000 to U+001F, U+007F to U+009F) or a line or paragraph separator escaped; a surrogate half kept as it is.</summary>
    private static string Written(char character) =>
        char.IsControl(character) || character is '\u2028' or '\u2029'
            ? "\\u" + ((int)character).ToString("x4", CultureInfo.InvariantCulture)
            : character.ToString();
}
