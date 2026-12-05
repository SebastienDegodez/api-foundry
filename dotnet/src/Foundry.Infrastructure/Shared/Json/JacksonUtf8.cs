using System.Text;
using System.Text.Json;
namespace Foundry.Infrastructure.Shared.Json;

/// <summary>
/// The text of a JSON string token as Jackson's UTF-8 parser (<c>UTF8StreamJsonParser</c>, jackson-core 2.21) gives it,
/// from its raw bytes: <see cref="Utf8JsonReader"/> checks the escapes but not the UTF-8, and its <c>GetString</c> refuses
/// what Jackson reads. Jackson refuses a start byte <c>0x80</c>–<c>0xBF</c> or <c>0xF8</c>–<c>0xFF</c> and a continuation
/// byte that is not <c>10xxxxxx</c>, even in a string it skips; it reads an overlong sequence (<c>C0 80</c> is U+0000) and
/// a 4-byte one past U+10FFFF without complaint; it refuses a 3-byte surrogate (<c>ED A0 80</c>) only in a string it
/// reads, value or name. A string it reads is bounded by its decoded length; a name by its unescaped UTF-8 length. An
/// escaped lone surrogate (<c>"a\ud83d"</c>) is kept as it is, as Jackson's <c>getText()</c> keeps it. Shared by the JSON
/// readers of Jackson's ports (HAR, OTLP).
/// </summary>
internal static class JacksonUtf8
{
    private enum Mode
    {
        Value,
        Name,
        Skip,
    }

    /// <summary>A string value the reader reads: at most that many characters, beyond, the exception <paramref name="beyond"/> gives.</summary>
    public static string Value(ReadOnlySpan<byte> raw, int mostCharacters, Func<Exception> beyond) =>
        Decode(raw, Mode.Value, mostCharacters, beyond, out _);

    /// <summary>A property name: at most that many bytes once unescaped, beyond, no JSON Jackson reads (its <c>maxNameLength</c>).</summary>
    public static string Name(ReadOnlySpan<byte> raw, int mostBytes)
    {
        return Decode(raw, Mode.Name, int.MaxValue, Unbounded, out _, mostBytes);
    }

    /// <summary>A string value the reader skips: only its UTF-8 start and continuation bytes are checked.</summary>
    public static void Skip(ReadOnlySpan<byte> raw) => Decode(raw, Mode.Skip, int.MaxValue, Unbounded, out _);

    private const int InitialCapacity = 256;

    private static void Within(long bytes, long mostBytes)
    {
        if (bytes > mostBytes)
        {
            throw new JsonException("Name length exceeds the maximum allowed");
        }
    }

    private static Exception Unbounded() => new InvalidOperationException("No bound");

    private static string Decode(ReadOnlySpan<byte> raw, Mode mode, int mostCharacters, Func<Exception> beyond, out long bytes, long mostBytes = long.MaxValue)
    {
        // Not sized to the whole raw string: a string past its bound is refused as soon as it is, before it is all decoded.
        var text = new StringBuilder(mode == Mode.Skip ? 0 : Math.Min(raw.Length, InitialCapacity));
        bytes = 0;
        var index = 0;
        while (index < raw.Length)
        {
            int first = raw[index];
            if (first == '\\')
            {
                var escaped = Escaped(raw, ref index);
                bytes += escaped < 0x80 ? 1 : escaped < 0x800 ? 2 : 3;
                Within(bytes, mostBytes);
                Append(text, mode, escaped, mostCharacters, beyond);
                continue;
            }

            var start = index;
            index++;
            if (first < 0x80)
            {
                Append(text, mode, (char)first, mostCharacters, beyond);
            }
            else if ((first & 0xE0) == 0xC0)
            {
                Append(text, mode, (char)(((first & 0x1F) << 6) | Continuation(raw, ref index)), mostCharacters, beyond);
            }
            else if ((first & 0xF0) == 0xE0)
            {
                var character = ((first & 0x0F) << 12) | (Continuation(raw, ref index) << 6) | Continuation(raw, ref index);
                if (mode != Mode.Skip && character is >= 0xD800 and <= 0xDFFF)
                {
                    throw new JsonException("Invalid UTF-8: Illegal surrogate character");
                }

                Append(text, mode, (char)character, mostCharacters, beyond);
            }
            else if ((first & 0xF8) == 0xF0)
            {
                var point = ((first & 0x07) << 18) | (Continuation(raw, ref index) << 12) | (Continuation(raw, ref index) << 6)
                    | Continuation(raw, ref index);
                point -= 0x10000;
                // Jackson writes the high surrogate of a value with |, of a name with +: an overlong sequence gives
                // different (meaningless) characters, kept as they are.
                Append(text, mode, (char)(mode == Mode.Name ? 0xD800 + (point >> 10) : 0xD800 | (point >> 10)), mostCharacters, beyond);
                Append(text, mode, (char)(0xDC00 | (point & 0x3FF)), mostCharacters, beyond);
            }
            else
            {
                throw new JsonException("Invalid UTF-8 start byte");
            }

            bytes += index - start;
            Within(bytes, mostBytes);
        }

        return mode == Mode.Skip ? "" : text.ToString();
    }

    private static int Continuation(ReadOnlySpan<byte> raw, ref int index)
    {
        // Past the end, Jackson reads the closing quote, which is no continuation byte either.
        if (index >= raw.Length || (raw[index] & 0xC0) != 0x80)
        {
            throw new JsonException("Invalid UTF-8 middle byte");
        }

        return raw[index++] & 0x3F;
    }

    /// <summary>The character of an escape; <see cref="Utf8JsonReader"/> has already refused a malformed one.</summary>
    private static char Escaped(ReadOnlySpan<byte> raw, ref int index)
    {
        var letter = (char)raw[index + 1];
        if (letter == 'u')
        {
            var unit = Convert.ToInt32(Encoding.ASCII.GetString(raw.Slice(index + 2, 4)), 16);
            index += 6;
            return (char)unit;
        }

        index += 2;
        return letter switch
        {
            'b' => '\b',
            'f' => '\f',
            'n' => '\n',
            'r' => '\r',
            't' => '\t',
            _ => letter,
        };
    }

    private static void Append(StringBuilder text, Mode mode, char character, int mostCharacters, Func<Exception> beyond)
    {
        if (mode == Mode.Skip)
        {
            return;
        }

        if (text.Length >= mostCharacters)
        {
            throw beyond();
        }

        text.Append(character);
    }
}
