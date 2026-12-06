using System.Text;

namespace Foundry.Infrastructure.Microcks;

/// <summary>Java's <c>URLEncoder.encode(text, UTF_8)</c>: letters, digits and <c>.-*_</c> kept, a space a <c>+</c>, the rest percent-encoded; a lone surrogate becomes <c>?</c>.</summary>
internal static class JavaUrlEncoder
{
    public static string Encode(string text)
    {
        var encoded = new StringBuilder();
        var bytes = new UTF8Encoding(false, false);
        for (var index = 0; index < text.Length; index++)
        {
            var character = text[index];
            if (char.IsAsciiLetterOrDigit(character) || character is '.' or '-' or '*' or '_')
            {
                encoded.Append(character);
            }
            else if (character == ' ')
            {
                encoded.Append('+');
            }
            else
            {
                var length = char.IsHighSurrogate(character) && index + 1 < text.Length && char.IsLowSurrogate(text[index + 1]) ? 2 : 1;
                var unit = text.Substring(index, length);
                index += length - 1;
                foreach (var value in length == 1 && char.IsSurrogate(character) ? "?"u8.ToArray() : bytes.GetBytes(unit))
                {
                    encoded.Append('%').Append(value.ToString("X2", System.Globalization.CultureInfo.InvariantCulture));
                }
            }
        }
        return encoded.ToString();
    }
}
