namespace Foundry.Api.Traffic;

/// <summary>
/// The gzip header (RFC 1952) read at once, before a byte is inflated: the magic <c>1f 8b</c> and the method 8, else
/// "Not in GZIP format" or "Unsupported compression method"; the flags' extra field, file name and comment skipped; the
/// header CRC16 checked when flagged, else "Corrupt GZIP header"; a body that ends first,
/// <see cref="EndOfStreamException"/>. Each refusal answers 400.
/// </summary>
internal static class GzipHeader
{
    private const int Magic = 0x8b1f;
    private const int Deflated = 8;
    private const int HeaderCrc = 2;
    private const int Extra = 4;
    private const int Name = 8;
    private const int Comment = 16;

    public static void Check(ReadOnlySpan<byte> body)
    {
        var position = 0;
        if (UShort(body, ref position) != Magic)
        {
            // Stryker disable once String : exception message, answered 400 without its text
            throw new InvalidDataException("Not in GZIP format");
        }

        if (UByte(body, ref position) != Deflated)
        {
            // Stryker disable once String : exception message, answered 400 without its text
            throw new InvalidDataException("Unsupported compression method");
        }

        var flags = UByte(body, ref position);
        Skip(body, ref position, 6);
        if ((flags & Extra) == Extra)
        {
            Skip(body, ref position, UShort(body, ref position));
        }

        if ((flags & Name) == Name)
        {
            SkipZeroTerminated(body, ref position);
        }

        if ((flags & Comment) == Comment)
        {
            SkipZeroTerminated(body, ref position);
        }

        if ((flags & HeaderCrc) == HeaderCrc)
        {
            var crc = (int)(Crc32(body[..position]) & 0xffff);
            if (UShort(body, ref position) != crc)
            {
                // Stryker disable once String : exception message, answered 400 without its text
                throw new InvalidDataException("Corrupt GZIP header");
            }
        }
    }

    private static int UByte(ReadOnlySpan<byte> body, ref int position) =>
        position < body.Length ? body[position++] : throw new EndOfStreamException();

    private static int UShort(ReadOnlySpan<byte> body, ref int position)
    {
        var low = UByte(body, ref position);
        return (UByte(body, ref position) << 8) | low;
    }

    private static void Skip(ReadOnlySpan<byte> body, ref int position, int count)
    {
        if (body.Length - position < count)
        {
            throw new EndOfStreamException();
        }

        position += count;
    }

    private static void SkipZeroTerminated(ReadOnlySpan<byte> body, ref int position)
    {
        while (UByte(body, ref position) != 0)
        {
        }
    }

    private static uint Crc32(ReadOnlySpan<byte> bytes)
    {
        var crc = 0xffffffffu;
        foreach (var value in bytes)
        {
            crc ^= value;
            for (var bit = 0; bit < 8; bit++)
            {
                crc = (crc & 1) == 1 ? (crc / 2) ^ 0xedb88320u : crc / 2;
            }
        }

        return ~crc;
    }
}
