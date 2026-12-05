using System.Globalization;
using System.Text.Json;

namespace Foundry.Infrastructure.Microcks;

/// <summary>A JSON answer of Microcks, read as the Java tree read it: a missing or mistyped field is empty, never an error.</summary>
internal readonly record struct MicrocksJson(JsonElement Node)
{
    public static MicrocksJson Missing { get; } = new(default);

    public IEnumerable<MicrocksJson> Elements() =>
        Node.ValueKind == JsonValueKind.Array ? Node.EnumerateArray().Select(element => new MicrocksJson(element)) : [];

    public IEnumerable<KeyValuePair<string, MicrocksJson>> Properties() =>
        Node.ValueKind == JsonValueKind.Object
            ? Node.EnumerateObject().Select(property => KeyValuePair.Create(property.Name, new MicrocksJson(property.Value)))
            : [];

    public MicrocksJson Path(string name) =>
        Node.ValueKind == JsonValueKind.Object && Node.TryGetProperty(name, out var found) ? new MicrocksJson(found) : Missing;

    /// <summary>The field as text: a string as it is, a number or a boolean as written, <c>null</c> for a JSON null, empty for a missing field or a container.</summary>
    public string AsText() => Node.ValueKind switch
    {
        JsonValueKind.String => Node.GetString() ?? string.Empty,
        JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False => Node.GetRawText(),
        JsonValueKind.Null => "null",
        _ => string.Empty,
    };

    public string AsText(string absent) => Node.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null ? absent : AsText();

    public bool AsBoolean(bool absent) => Node.ValueKind switch
    {
        JsonValueKind.True => true,
        JsonValueKind.False => false,
        JsonValueKind.String => bool.TryParse(Node.GetString(), out var parsed) ? parsed : absent,
        _ => absent,
    };

    public long AsLong(long absent) =>
        Node.ValueKind == JsonValueKind.Number && Node.TryGetInt64(out var number) ? number
        : Node.ValueKind == JsonValueKind.String && long.TryParse(Node.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var text) ? text
        : absent;
}
