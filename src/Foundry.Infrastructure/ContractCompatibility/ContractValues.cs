using System.Buffers;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using Foundry.Infrastructure.ContractAudits;

namespace Foundry.Infrastructure.ContractCompatibility;

/// <summary>
/// A value a contract writes, a default or an example, as a text to read: a single value as it is written, a list or an object as
/// compact JSON. An empty text in quotes is written <c>""</c>, so that it is seen.
/// </summary>
internal static partial class ContractValues
{
    /// <summary>The longest value written, and the deepest list or object: beyond, it is left out rather than cut.</summary>
    private const int LongestText = 10_000;
    private const int Deepest = 64;

    private static readonly JsonWriterOptions Readable = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    [GeneratedRegex(@"^(true|false|-?(0|[1-9]\d*)(\.\d+)?([eE][+-]?\d+)?)$")]
    private static partial Regex Literal { get; }

    /// <summary>The value as a text; none for no value, one left blank, or one too long or nested too deep to be read.</summary>
    internal static string? Text(YamlNode? node) => node switch
    {
        null => null,
        YamlScalar { Plain: true, Value: "" } => null,
        YamlScalar { Value.Length: > LongestText } => null,
        YamlScalar scalar when IsNull(scalar) => "null",
        YamlScalar scalar => string.IsNullOrWhiteSpace(scalar.Value) ? "\"" + scalar.Value + "\"" : scalar.Value,
        _ => Json(node),
    };

    private static string? Json(YamlNode node)
    {
        var written = new ArrayBufferWriter<byte>();
        using var json = new Utf8JsonWriter(written, Readable);
        var whole = Write(json, node, 0);
        json.Flush();
        return whole && written.WrittenCount <= LongestText ? Encoding.UTF8.GetString(written.WrittenSpan) : null;
    }

    /// <summary>Writes the node, whole unless it is too long or too deep: a loop of anchors ends there.</summary>
    private static bool Write(Utf8JsonWriter json, YamlNode node, int depth)
    {
        if (depth > Deepest || node is YamlScalar { Value.Length: > LongestText } || json.BytesCommitted + json.BytesPending > LongestText)
        {
            return false;
        }

        switch (node)
        {
            case YamlMapping map:
                json.WriteStartObject();
                var members = map.Entries.Where(entry => entry.Key is YamlScalar).All(entry =>
                {
                    json.WritePropertyName(((YamlScalar)entry.Key).Value);
                    return Write(json, entry.Value, depth + 1);
                });
                return members && Ended(json.WriteEndObject);
            case YamlSequence list:
                json.WriteStartArray();
                return list.Items.All(item => Write(json, item, depth + 1)) && Ended(json.WriteEndArray);
            default:
                WriteScalar(json, (YamlScalar)node);
                return true;
        }
    }

    private static void WriteScalar(Utf8JsonWriter json, YamlScalar scalar)
    {
        if (IsNull(scalar))
        {
            json.WriteNullValue();
        }
        else if (scalar.Plain && Literal.IsMatch(scalar.Value))
        {
            json.WriteRawValue(scalar.Value);
        }
        else
        {
            json.WriteStringValue(scalar.Value);
        }
    }

    private static bool Ended(Action end)
    {
        end();
        return true;
    }

    private static bool IsNull(YamlScalar scalar) => scalar is { Plain: true, Value: "" or "~" or "null" or "Null" or "NULL" };
}
