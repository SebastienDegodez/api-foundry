using System.Text;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// The text of a file and how its bytes spell it (FR-505): its encoding, as its first bytes mark it, UTF-8 without a mark. A file
/// is read only when its text gives back its very bytes, so that a change of a few characters changes nothing else.
/// </summary>
internal sealed class EncodedText
{
    /// <summary>The encodings a mark tells, the longest marks first: that of UTF-32 starts as that of UTF-16 does.</summary>
    private static readonly Encoding[] Marked =
    [
        new UTF32Encoding(bigEndian: false, byteOrderMark: true, throwOnInvalidCharacters: true),
        new UTF32Encoding(bigEndian: true, byteOrderMark: true, throwOnInvalidCharacters: true),
        new UTF8Encoding(encoderShouldEmitUTF8Identifier: true, throwOnInvalidBytes: true),
        new UnicodeEncoding(bigEndian: false, byteOrderMark: true, throwOnInvalidBytes: true),
        new UnicodeEncoding(bigEndian: true, byteOrderMark: true, throwOnInvalidBytes: true),
    ];

    private static readonly UTF8Encoding Plain = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    private readonly Encoding encoding;

    private EncodedText(string text, Encoding encoding)
    {
        Text = text;
        this.encoding = encoding;
    }

    public string Text { get; }

    /// <summary>The text these bytes spell; none when they are of another encoding.</summary>
    public static EncodedText? Of(byte[] bytes)
    {
        var encoding = Array.Find(Marked, marked => bytes.AsSpan().StartsWith(marked.Preamble)) ?? Plain;
        try
        {
            var read = new EncodedText(encoding.GetString(bytes, encoding.Preamble.Length, bytes.Length - encoding.Preamble.Length), encoding);
            return read.With(read.Text).AsSpan().SequenceEqual(bytes) ? read : null;
        }
        catch (ArgumentException)
        {
            return null; // bytes that spell no character
        }
    }

    /// <summary>The bytes of this text in the same encoding.</summary>
    public byte[] With(string text) => [.. encoding.Preamble, .. encoding.GetBytes(text)];
}
