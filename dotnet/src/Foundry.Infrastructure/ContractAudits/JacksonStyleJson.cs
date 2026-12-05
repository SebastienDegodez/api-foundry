using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;

namespace Foundry.Infrastructure.ContractAudits;

/// <summary>
/// Writes a JSON tree as Jackson's default pretty printer does (<c>"key" : value</c>, an array on the line of its
/// first element, <c>[ ]</c> and <c>{ }</c> when empty), so that the SARIF of the Java and of the .NET CLI are the same
/// bytes. Reflection-free: it walks <see cref="JsonNode"/>s built by hand.
/// </summary>
internal static class JacksonStyleJson
{
    private const string Indentation = "  ";

    public static string Write(JsonNode node)
    {
        var text = new StringBuilder();
        Append(text, node, 0);
        return text.ToString();
    }

    private static void Append(StringBuilder text, JsonNode? node, int depth)
    {
        switch (node)
        {
            case JsonObject jsonObject:
                Object(text, jsonObject, depth);
                break;
            case JsonArray array:
                Array(text, array, depth);
                break;
            case JsonValue value:
                Value(text, value);
                break;
            default:
                text.Append("null");
                break;
        }
    }

    private static void Object(StringBuilder text, JsonObject jsonObject, int depth)
    {
        if (jsonObject.Count == 0)
        {
            text.Append("{ }");
            return;
        }
        text.Append("{\n");
        text.AppendJoin(",\n", jsonObject.Select(property => Property(property, depth + 1)));
        text.Append('\n').Append(string.Concat(Enumerable.Repeat(Indentation, depth))).Append('}');
    }

    private static string Property(KeyValuePair<string, JsonNode?> property, int depth)
    {
        var line = new StringBuilder(string.Concat(Enumerable.Repeat(Indentation, depth)));
        Quoted(line, property.Key);
        line.Append(" : ");
        Append(line, property.Value, depth);
        return line.ToString();
    }

    /// <summary>An array does not indent: its elements follow <c>[ </c>, separated by <c>, </c>.</summary>
    private static void Array(StringBuilder text, JsonArray array, int depth)
    {
        if (array.Count == 0)
        {
            text.Append("[ ]");
            return;
        }
        text.Append("[ ");
        text.AppendJoin(", ", array.Select(element => Rendered(element, depth)));
        text.Append(" ]");
    }

    private static string Rendered(JsonNode? element, int depth)
    {
        var text = new StringBuilder();
        Append(text, element, depth);
        return text.ToString();
    }

    private static void Value(StringBuilder text, JsonValue value)
    {
        if (value.TryGetValue<string>(out var word))
        {
            Quoted(text, word);
            return;
        }
        text.Append(value.TryGetValue<int>(out var number) ? number.ToString(CultureInfo.InvariantCulture) : value.ToJsonString());
    }

    /// <summary>A string as Jackson writes it: quote, backslash and control characters escaped, the rest as is.</summary>
    private static void Quoted(StringBuilder text, string word)
    {
        text.Append('"');
        foreach (var character in word)
        {
            text.Append(Escaped(character));
        }
        text.Append('"');
    }

    private static string Escaped(char character) => character switch
    {
        '"' => "\\\"",
        '\\' => "\\\\",
        '\n' => "\\n",
        '\r' => "\\r",
        '\t' => "\\t",
        '\b' => "\\b",
        '\f' => "\\f",
        < ' ' => "\\u" + ((int)character).ToString("x4", CultureInfo.InvariantCulture),
        _ => character.ToString(),
    };
}
