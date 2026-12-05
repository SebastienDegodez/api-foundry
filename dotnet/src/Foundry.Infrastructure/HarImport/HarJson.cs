using System.Text;
using System.Text.Json;
using Foundry.Application.Traffic;
using Foundry.Infrastructure.Shared.Json;

namespace Foundry.Infrastructure.HarImport;

/// <summary>
/// The JSON tokens of a HAR file one by one, under the stream constraints the Java reader gave Jackson's streaming
/// parser (<c>StreamReadConstraints</c>): nesting at most <see cref="MostNesting"/> deep, at most <see cref="MostTokens"/>
/// tokens (beyond, <see cref="RecordingTooLargeException"/>), a string it reads at most
/// <see cref="MostValueCharacters"/> characters (beyond, too large; a string it skips is not measured, as Jackson does
/// not), a number at most <see cref="MostNumberLength"/> digits and a name at most <see cref="MostNameLength"/> bytes
/// (Jackson's defaults; beyond, not a HAR, thrown as a <see cref="JsonException"/>). A string is checked as UTF-8 by
/// <see cref="JacksonUtf8"/> when it is read, or when the next token is asked for if it was not.
/// </summary>
internal ref struct HarJson
{
    internal const int MostNesting = 32;
    internal const int MostValueCharacters = 4 * 1024 * 1024;
    internal const long MostTokens = 8_000_000L;
    private const int MostNumberLength = 400;
    private const int MostNameLength = 50_000;

    private Utf8JsonReader reader;
    private long tokens;
    private bool unreadString;
    private bool ended;

    public HarJson(ReadOnlySpan<byte> utf8)
    {
        reader = new Utf8JsonReader(utf8, new JsonReaderOptions { MaxDepth = MostNesting });
        Name = "";
    }

    /// <summary>The current token; <see cref="JsonTokenType.None"/> before the first and after the last.</summary>
    public readonly JsonTokenType Token => ended ? JsonTokenType.None : reader.TokenType;

    /// <summary>The last property name met.</summary>
    public string Name { get; private set; }

    /// <summary>Whether the current token is a scalar value (Jackson's <c>isScalarValue</c>).</summary>
    public readonly bool IsScalar => Token is JsonTokenType.String or JsonTokenType.Number or JsonTokenType.True
        or JsonTokenType.False or JsonTokenType.Null;

    /// <summary>Moves to the next token; false at the end of the input.</summary>
    public bool Next()
    {
        if (unreadString)
        {
            unreadString = false;
            JacksonUtf8.Skip(reader.ValueSpan);
        }

        if (!reader.Read())
        {
            ended = true;
            return false;
        }

        if (++tokens > MostTokens)
        {
            throw new RecordingTooLargeException(RecordingBound.Tokens, MostTokens);
        }

        switch (reader.TokenType)
        {
            case JsonTokenType.PropertyName:
                Name = JacksonUtf8.Name(reader.ValueSpan, MostNameLength);
                break;
            case JsonTokenType.Number:
                CheckNumber(reader.ValueSpan);
                break;
            case JsonTokenType.String:
                unreadString = true;
                break;
        }

        return true;
    }

    /// <summary>The text of the current string token, read.</summary>
    public string Text()
    {
        unreadString = false;
        return JacksonUtf8.Value(
            reader.ValueSpan,
            MostValueCharacters,
            static () => new RecordingTooLargeException(RecordingBound.ValueCharacters, MostValueCharacters));
    }

    /// <summary>The current scalar as text, that default for <c>null</c> (Jackson's <c>getValueAsString(default)</c>).</summary>
    public string ValueAsString(string fallback) => Token switch
    {
        JsonTokenType.String => Text(),
        JsonTokenType.Number => Encoding.ASCII.GetString(reader.ValueSpan),
        JsonTokenType.True => "true",
        JsonTokenType.False => "false",
        _ => fallback,
    };

    /// <summary>Skips the object or array that starts at the current token, token by token; nothing for a scalar.</summary>
    public void SkipChildren()
    {
        if (Token is not (JsonTokenType.StartObject or JsonTokenType.StartArray))
        {
            return;
        }

        var depth = reader.CurrentDepth;
        while (Next())
        {
            if (Token is JsonTokenType.EndObject or JsonTokenType.EndArray && reader.CurrentDepth == depth)
            {
                return;
            }
        }

        throw new JsonException("Unexpected end of input");
    }

    /// <summary>Jackson counts the digits of the integer, fraction and exponent parts of a number.</summary>
    private static void CheckNumber(ReadOnlySpan<byte> number)
    {
        var digits = 0;
        foreach (var character in number)
        {
            digits += char.IsAsciiDigit((char)character) ? 1 : 0;
        }

        if (digits > MostNumberLength)
        {
            throw new JsonException("Number value length exceeds the maximum allowed");
        }
    }
}
