using System.Globalization;
using System.Numerics;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Foundry.Application.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Ai;

/// <summary>
/// The text an AI engine answered, untrusted (E4.5): its first JSON object, from its first <c>{</c> to its last <c>}</c>,
/// and in it one reply per gap by its number: a JSON number, string or boolean, or an object
/// <c>{"value": …, "skill": "&lt;name&gt;"}</c> naming the skill that shaped it (E4.1), a name of at most
/// <see cref="LongestSkill"/> characters. JSON is read with bounded nesting (<see cref="Deepest"/>) and number lengths
/// (<see cref="LongestNumber"/>); a number whose scale or precision goes beyond <see cref="LongestNumber"/> is no value:
/// <c>1e999999999</c> would otherwise be written as a billion digits.
/// </summary>
internal static class AiAnswerText
{
    internal const int LongestNumber = 512;
    internal const int Deepest = 32;
    internal const int LongestSkill = 64;

    private const string ValueName = "value";
    private const string SkillName = "skill";

    private static readonly JsonDocumentOptions Bounded = new() { MaxDepth = Deepest };
    private static readonly JsonWriterOptions Unescaped = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>
    /// The first JSON object of the text (what follows it is never read); none when it holds none. The caller disposes it.
    /// A number longer than <see cref="LongestNumber"/> characters, or whose exponent no integer holds, makes the text no
    /// JSON here.
    /// </summary>
    internal static JsonDocument? JsonObject(string text)
    {
        var start = text.IndexOf('{', StringComparison.Ordinal);
        var end = text.LastIndexOf('}');
        if (start < 0 || end < start)
        {
            return null;
        }

        var json = Encoding.UTF8.GetBytes(text.AsSpan(start, end - start + 1).ToString());
        JsonDocument? document = null;
        try
        {
            var reader = new Utf8JsonReader(json, new JsonReaderOptions { MaxDepth = Deepest });
            reader.Read();
            document = JsonDocument.ParseValue(ref reader);
            if (document.RootElement.ValueKind == JsonValueKind.Object && NumbersWithinBounds(document.RootElement))
            {
                return document;
            }
        }
        catch (JsonException)
        {
            // Not JSON, or nested beyond the bound: no object.
        }

        document?.Dispose();
        return null;
    }

    /// <summary>One reply per gap, by its number: a number, a string or a boolean, and the skill it names, each if any.</summary>
    internal static ValueList<AiReply> Replies(JsonElement answer, int gaps) =>
        [.. Enumerable.Range(1, gaps).Select(number => Reply(Member(answer, number.ToString(CultureInfo.InvariantCulture))))];

    private static AiReply Reply(JsonElement? member) =>
        member is { } found ? new AiReply(Scalar(Proposed(found)), SkillOf(found)) : new AiReply(null, null);

    /// <summary>The value itself, or the value an object holds under <c>value</c>.</summary>
    private static JsonElement? Proposed(JsonElement answer) => answer.ValueKind == JsonValueKind.Object ? Member(answer, ValueName) : answer;

    private static string? SkillOf(JsonElement answer) =>
        answer.ValueKind == JsonValueKind.Object && Member(answer, SkillName) is { ValueKind: JsonValueKind.String } name
        && name.GetString() is { Length: <= LongestSkill } skill
            ? skill
            : null;

    /// <summary>The member of an object; the last when it is written twice, as the JSON readers of the other stacks do.</summary>
    private static JsonElement? Member(JsonElement element, string name)
    {
        JsonElement? found = null;
        foreach (var property in element.EnumerateObject())
        {
            if (property.NameEquals(name))
            {
                found = property.Value;
            }
        }

        return found;
    }

    private static string? Scalar(JsonElement? value) => value is not { } element
        ? null
        : element.ValueKind switch
        {
            JsonValueKind.String => Written(writer => writer.WriteStringValue(element.GetString())),
            JsonValueKind.True => "true",
            JsonValueKind.False => "false",
            JsonValueKind.Number => Number(element.GetRawText()),
            _ => null,
        };

    private static string Written(Action<Utf8JsonWriter> write)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream, Unescaped))
        {
            write(writer);
        }

        return Encoding.UTF8.GetString(stream.ToArray());
    }

    /// <summary>
    /// A number as a plain decimal text, the digits it was written with (<c>12.50</c> stays <c>12.50</c>, <c>1e2</c> is
    /// <c>100</c>); none when its scale or its precision goes beyond <see cref="LongestNumber"/>.
    /// </summary>
    private static string? Number(string raw)
    {
        if (raw.AsSpan().IndexOfAny('.', 'e', 'E') < 0)
        {
            return raw == "-0" ? "0" : raw;
        }

        var (unscaled, scale) = Decimal(raw);
        if (Math.Abs(scale) > LongestNumber || unscaled.Length > LongestNumber)
        {
            return null;
        }

        var negative = raw[0] == '-' && unscaled != "0";
        var places = (int)scale; // within LongestNumber, checked above
        var plain = places switch
        {
            0 => unscaled,
            < 0 => unscaled == "0" ? "0" : unscaled + new string('0', -places),
            _ => unscaled.Length > places
                ? unscaled[..^places] + "." + unscaled[^places..]
                : "0." + new string('0', places - unscaled.Length) + unscaled,
        };
        return negative ? "-" + plain : plain;
    }

    /// <summary>The digits of a JSON number without leading zeros and its scale (the digits after the point, less the exponent).</summary>
    private static (string Unscaled, long Scale) Decimal(string raw)
    {
        var text = raw.TrimStart('-');
        var exponentAt = text.AsSpan().IndexOfAny('e', 'E');
        var mantissa = exponentAt < 0 ? text : text[..exponentAt];
        var exponent = exponentAt < 0 ? 0L : Exponent(text[(exponentAt + 1)..]);
        var point = mantissa.IndexOf('.', StringComparison.Ordinal);
        var digits = point < 0 ? mantissa : mantissa.Remove(point, 1);
        var scale = (point < 0 ? 0L : mantissa.Length - point - 1) - exponent;
        var trimmed = digits.TrimStart('0');
        return (trimmed.Length == 0 ? "0" : trimmed, scale);
    }

    private static long Exponent(string text) => long.Parse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);

    /// <summary>
    /// Whether every number of the value is at most <see cref="LongestNumber"/> characters long and has an exponent an
    /// <see cref="int"/> holds, as the JSON reader of the Java core refused the others.
    /// </summary>
    private static bool NumbersWithinBounds(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.Object => element.EnumerateObject().All(property => NumbersWithinBounds(property.Value)),
        JsonValueKind.Array => element.EnumerateArray().All(NumbersWithinBounds),
        JsonValueKind.Number => NumberWithinBounds(element.GetRawText()),
        _ => true,
    };

    private static bool NumberWithinBounds(string number)
    {
        if (number.Length > LongestNumber)
        {
            return false;
        }

        var exponentAt = number.AsSpan().IndexOfAny('e', 'E');
        return exponentAt < 0
            || (BigInteger.TryParse(number.AsSpan(exponentAt + 1), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var exponent)
                && exponent >= int.MinValue && exponent <= int.MaxValue);
    }
}
