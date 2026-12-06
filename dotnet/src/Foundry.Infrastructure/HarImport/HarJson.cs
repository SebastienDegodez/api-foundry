using System.Text;
using System.Text.Json;
using Foundry.Application.Traffic;

namespace Foundry.Infrastructure.HarImport;

/// <summary>
/// The JSON tokens of a HAR file one by one (<see cref="Utf8JsonReader"/>, a UTF-8 byte order mark skipped), bounded:
/// nesting at most <see cref="MostNesting"/> deep, at most <see cref="MostTokens"/> tokens (beyond,
/// <see cref="RecordingTooLargeException"/>), a string it reads at most <see cref="MostValueCharacters"/> characters
/// (beyond, too large; a string it skips is not decoded) and a name at most <see cref="MostNameLength"/> bytes (beyond,
/// not a HAR, thrown as a <see cref="JsonException"/>).
/// </summary>
internal ref struct HarJson
{
    internal const int MostNesting = 32;
    internal const int MostValueCharacters = 4 * 1024 * 1024;
    internal const long MostTokens = 8_000_000L;
    private const int MostNameLength = 50_000;

    private Utf8JsonReader reader;
    private long tokens;
    private bool ended;

    public HarJson(ReadOnlySpan<byte> json)
    {
        reader = new Utf8JsonReader(json.StartsWith((ReadOnlySpan<byte>)[0xEF, 0xBB, 0xBF]) ? json[3..] : json, new JsonReaderOptions { MaxDepth = MostNesting });
        Name = "";
    }

    /// <summary>The current token; <see cref="JsonTokenType.None"/> before the first and after the last.</summary>
    public readonly JsonTokenType Token => ended ? JsonTokenType.None : reader.TokenType;

    /// <summary>The last property name met.</summary>
    public string Name { get; private set; }

    /// <summary>Whether the current token is a scalar value.</summary>
    public readonly bool IsScalar => Token is JsonTokenType.String or JsonTokenType.Number or JsonTokenType.True
        or JsonTokenType.False or JsonTokenType.Null;

    /// <summary>Moves to the next token; false at the end of the input.</summary>
    public bool Next()
    {
        if (!reader.Read())
        {
            ended = true;
            return false;
        }

        if (++tokens > MostTokens)
        {
            throw new RecordingTooLargeException(RecordingBound.Tokens, MostTokens);
        }

        if (reader.TokenType == JsonTokenType.PropertyName)
        {
            Name = reader.ValueSpan.Length <= MostNameLength ? reader.GetString()! : throw new JsonException("A name too long in a HAR");
        }

        return true;
    }

    /// <summary>The text of the current string token, read.</summary>
    public readonly string Text()
    {
        // A string of no more bytes than the bound holds no more characters; a longer one is measured once decoded.
        var text = reader.GetString()!;
        return text.Length <= MostValueCharacters
            ? text
            : throw new RecordingTooLargeException(RecordingBound.ValueCharacters, MostValueCharacters);
    }

    /// <summary>The current scalar as text, that default for <c>null</c>.</summary>
    public readonly string ValueAsString(string fallback) => Token switch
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
}
