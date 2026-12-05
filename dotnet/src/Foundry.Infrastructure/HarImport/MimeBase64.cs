namespace Foundry.Infrastructure.HarImport;

/// <summary>
/// Java's <c>Base64.getMimeDecoder().decode(String)</c> (JDK 21), ported as it is: <see cref="Convert.FromBase64String"/>
/// refuses what it accepts. The text is read as ISO-8859-1 (a character past U+00FF is <c>?</c>); a byte outside the
/// alphabet is skipped, also after the padding; a padding in the wrong place, or a last unit of a single character, is
/// refused with <see cref="FormatException"/>.
/// </summary>
internal static class MimeBase64
{
    private const int Padding = -2;
    private const int Outside = -1;
    private const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/";

    public static byte[] Decode(string text)
    {
        var source = text.Select(character => character > 0xFF ? (byte)'?' : (byte)character).ToArray();
        var decoded = new List<byte>(source.Length / 4 * 3);
        var bits = 0;
        var shiftTo = 18;
        var position = 0;
        while (position < source.Length)
        {
            var value = Of(source[position++]);
            if (value == Padding)
            {
                // "=" alone, or "xx=" not followed by a second "=": Java's "wrong 4-byte ending unit".
                if ((shiftTo == 6 && (position == source.Length || source[position++] != '=')) || shiftTo == 18)
                {
                    throw new FormatException("Input byte array has wrong 4-byte ending unit");
                }

                break;
            }

            if (value == Outside)
            {
                continue;
            }

            bits |= value << shiftTo;
            shiftTo -= 6;
            if (shiftTo < 0)
            {
                decoded.Add((byte)(bits >> 16));
                decoded.Add((byte)(bits >> 8));
                decoded.Add((byte)bits);
                shiftTo = 18;
                bits = 0;
            }
        }

        switch (shiftTo)
        {
            case 6:
                decoded.Add((byte)(bits >> 16));
                break;
            case 0:
                decoded.Add((byte)(bits >> 16));
                decoded.Add((byte)(bits >> 8));
                break;
            case 12:
                throw new FormatException("Last unit does not have enough valid bits");
        }

        // After the padding only bytes outside the alphabet may follow, and Java's MIME decoder skips "=" there too.
        return source.Skip(position).Any(rest => Of(rest) >= 0)
            ? throw new FormatException("Input byte array has incorrect ending byte")
            : [.. decoded];
    }

    private static int Of(byte character) => character == '=' ? Padding : Alphabet.IndexOf((char)character, StringComparison.Ordinal);
}
