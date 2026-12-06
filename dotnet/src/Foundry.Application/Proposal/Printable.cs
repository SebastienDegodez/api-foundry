using System.Globalization;
using System.Text;

namespace Foundry.Application.Proposal;

/// <summary>
/// A text as a log line may hold it: every control character, line breaks included, written as its <c>\uXXXX</c>
/// escape, so that a value a caller chose never forges a line of its own.
/// </summary>
public static class Printable
{
    private const char LineSeparator = (char)0x2028;
    private const char ParagraphSeparator = (char)0x2029;

    public static string Of(string? text)
    {
        StringBuilder printable = new();
        foreach (var character in text ?? "null")
        {
            if (char.IsControl(character) || character == LineSeparator || character == ParagraphSeparator)
            {
                printable.Append("\\u").Append(((int)character).ToString("x4", CultureInfo.InvariantCulture));
            }
            else
            {
                printable.Append(character);
            }
        }

        return printable.ToString();
    }
}
