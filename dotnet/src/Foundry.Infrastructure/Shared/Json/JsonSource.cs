using System.Text;
using System.Text.Json;

namespace Foundry.Infrastructure.Shared.Json;

/// <summary>
/// The UTF-8 bytes of a JSON file, as Jackson's <c>ByteSourceJsonBootstrapper</c> detects its encoding: a UTF-32 or
/// UTF-16 byte order mark, or the zero bytes of a first ASCII character, give UTF-32 or UTF-16 (transcoded here, as
/// <see cref="Utf8JsonReader"/> reads UTF-8 only); a UTF-8 byte order mark is skipped (<see cref="Utf8JsonReader"/>
/// refuses it); the unusual UCS-4 orders 2143 and 3412 are no JSON; anything else is UTF-8 as it is. Shared by the JSON
/// readers of Jackson's ports (HAR, OTLP).
/// </summary>
internal static class JsonSource
{
    /// <summary>The bytes of the UTF-8 byte order mark, which Jackson skips and counts in its byte offset.</summary>
    private const int Utf8BomBytes = 3;

    public static ReadOnlySpan<byte> Utf8(ReadOnlySpan<byte> file) => Utf8(file, out _);

    /// <summary>
    /// The UTF-8 bytes of the file, and where the first of them stands in the file as Jackson's byte offset counts it:
    /// past a UTF-8 byte order mark, or unknown (<c>-1</c>) for a file transcoded from UTF-16 or UTF-32.
    /// </summary>
    public static ReadOnlySpan<byte> Utf8(ReadOnlySpan<byte> file, out long offset)
    {
        offset = 0;
        if (file.Length >= 4 && file[0] == 0xEF && file[1] == 0xBB && file[2] == 0xBF)
        {
            offset = Utf8BomBytes;
            return file[Utf8BomBytes..];
        }

        byte[]? transcoded = null;
        if (file.Length >= 4)
        {
            var quad = (uint)((file[0] << 24) | (file[1] << 16) | (file[2] << 8) | file[3]);
            transcoded = Bom(file, quad) ?? Utf32(file, quad) ?? Utf16(file, quad >> 16);
        }
        else if (file.Length >= 2)
        {
            transcoded = Utf16(file, (uint)((file[0] << 8) | file[1]));
        }

        if (transcoded is null)
        {
            return file;
        }

        offset = -1;
        return transcoded;
    }

    private static byte[]? Bom(ReadOnlySpan<byte> file, uint quad)
    {
        switch (quad)
        {
            case 0x0000FEFF:
                return Transcoded(new UTF32Encoding(bigEndian: true, byteOrderMark: false, throwOnInvalidCharacters: true), file[4..]);
            case 0xFFFE0000:
                return Transcoded(new UTF32Encoding(bigEndian: false, byteOrderMark: false, throwOnInvalidCharacters: true), file[4..]);
            case 0x0000FFFE:
            case 0xFEFF0000:
                throw new JsonException("Unsupported UCS-4 endianness");
        }

        return (quad >> 16) switch
        {
            0xFEFF => Transcoded(new UnicodeEncoding(bigEndian: true, byteOrderMark: false), file[2..]),
            0xFFFE => Transcoded(new UnicodeEncoding(bigEndian: false, byteOrderMark: false), file[2..]),
            _ => null,
        };
    }

    private static byte[]? Utf32(ReadOnlySpan<byte> file, uint quad)
    {
        if (quad >> 8 == 0)
        {
            return Transcoded(new UTF32Encoding(bigEndian: true, byteOrderMark: false, throwOnInvalidCharacters: true), file);
        }

        if ((quad & 0x00FFFFFF) == 0)
        {
            return Transcoded(new UTF32Encoding(bigEndian: false, byteOrderMark: false, throwOnInvalidCharacters: true), file);
        }

        return (quad & ~0x00FF0000u) == 0 || (quad & ~0x0000FF00u) == 0
            ? throw new JsonException("Unsupported UCS-4 endianness")
            : null;
    }

    private static byte[]? Utf16(ReadOnlySpan<byte> file, uint pair)
    {
        if ((pair & 0xFF00) == 0)
        {
            return Transcoded(new UnicodeEncoding(bigEndian: true, byteOrderMark: false), file);
        }

        return (pair & 0x00FF) == 0 ? Transcoded(new UnicodeEncoding(bigEndian: false, byteOrderMark: false), file) : null;
    }

    private static byte[] Transcoded(Encoding encoding, ReadOnlySpan<byte> file) => Encoding.UTF8.GetBytes(encoding.GetString(file));
}
