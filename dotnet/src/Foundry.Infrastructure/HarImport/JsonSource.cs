using System.Text;
using System.Text.Json;

namespace Foundry.Infrastructure.HarImport;

/// <summary>
/// The UTF-8 bytes of a JSON file, as Jackson's <c>ByteSourceJsonBootstrapper</c> detects its encoding: a UTF-32 or
/// UTF-16 byte order mark, or the zero bytes of a first ASCII character, give UTF-32 or UTF-16 (transcoded here, as
/// <see cref="Utf8JsonReader"/> reads UTF-8 only); a UTF-8 byte order mark is skipped (<see cref="Utf8JsonReader"/>
/// refuses it); the unusual UCS-4 orders 2143 and 3412 are no JSON; anything else is UTF-8 as it is.
/// </summary>
internal static class JsonSource
{
    public static ReadOnlySpan<byte> Utf8(ReadOnlySpan<byte> file)
    {
        if (file.Length >= 4)
        {
            var quad = (uint)((file[0] << 24) | (file[1] << 16) | (file[2] << 8) | file[3]);
            var transcoded = Bom(file, quad) ?? Utf32(file, quad) ?? Utf16(file, quad >> 16);
            return transcoded is null ? file : transcoded;
        }

        var sixteen = file.Length >= 2 ? Utf16(file, (uint)((file[0] << 8) | file[1])) : null;
        return sixteen is null ? file : sixteen;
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
            _ => quad >> 8 == 0xEFBBBF ? file[3..].ToArray() : null,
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
