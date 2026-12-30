using System.Text.Json.Nodes;
using Foundry.Infrastructure.ContractCompatibility;

namespace Foundry.Infrastructure.Grpc;

/// <summary>
/// The types of the <c>.proto</c> files as schemas of the JSON protobuf writes them in: a whole number of 64 bits is a text, a date a text,
/// a field bears its name in JSON. For the design (<paramref name="designed"/>), a schema says what to give a value to: every field but one marked
/// <c>optional</c>, of an exclusive choice its first member alone, and a field whose value no contract tells is required without being described, so that the
/// design says it is to complete. For the checks, it says what the contract refuses, but two members of an exclusive choice (<see cref="GrpcChoices"/>).
/// </summary>
internal sealed class GrpcSchemas(GrpcFileTypes types, bool designed)
{
    private const string Google = "google.protobuf.";
    private const string Place = "#/components/schemas/";

    /// <summary>The scalar each wrapper of Google holds.</summary>
    private static readonly Dictionary<string, string> Wrapped = new(StringComparer.Ordinal)
    {
        ["DoubleValue"] = "double",
        ["FloatValue"] = "float",
        ["Int64Value"] = "int64",
        ["UInt64Value"] = "uint64",
        ["Int32Value"] = "int32",
        ["UInt32Value"] = "uint32",
        ["BoolValue"] = "bool",
        ["StringValue"] = "string",
        ["BytesValue"] = "bytes",
    };

    /// <summary>The full name of the type a message or a method names; none when no file read declares it. Google's are named whole.</summary>
    internal static string? Named(GrpcFileTypes types, string scope, string type) =>
        type.TrimStart('.').StartsWith(Google, StringComparison.Ordinal) ? type.TrimStart('.') : types.Resolved(scope, type, _ => { });

    internal static bool IsOfGoogle(string name) => name.StartsWith(Google, StringComparison.Ordinal);

    /// <summary>Whether a message of that type is an object in JSON, as one an examples file holds is: the other types of Google are written as a value.</summary>
    internal static bool HasFields(string name) => !IsOfGoogle(name) || name[Google.Length..] is "Empty" or "Struct";

    /// <summary>The schema of a value of that type, named whole; none when the design has nothing to tell of it.</summary>
    internal JsonObject? Of(string name)
    {
        if (IsOfGoogle(name))
        {
            return OfGoogle(name[Google.Length..]);
        }

        return GrpcFileTypes.IsScalar(name) ? Scalar(name) : new JsonObject { ["$ref"] = Place + name };
    }

    /// <summary>The component of a message or of an enumeration the files declare.</summary>
    internal JsonObject Component(string name) =>
        types.Message(name) is { } message ? Message(name, message) : Enumeration(types.Enumeration(name)!.Values);

    /// <summary>
    /// The names of an enumeration. For the design, one for each number, since the mock answers the first alone, and as the value to give first one that
    /// says something when the zero one is there to say that none is given.
    /// </summary>
    private JsonObject Enumeration(IReadOnlyList<ProtoValue> values)
    {
        IReadOnlyList<ProtoValue> told = designed ? [.. values.DistinctBy(value => value.Number)] : values;
        var schema = new JsonObject { ["type"] = "string", ["enum"] = Names(told.Select(value => value.Name)) };
        if (designed && told.Any(value => value.Number == 0 && SaysNone(value.Name)) && told.FirstOrDefault(value => value.Number != 0) is { } first)
        {
            schema["example"] = first.Name;
        }

        return schema;
    }

    private static bool SaysNone(string name) => name is "UNSPECIFIED" or "UNKNOWN" || name.EndsWith("_UNSPECIFIED", StringComparison.Ordinal) || name.EndsWith("_UNKNOWN", StringComparison.Ordinal);

    private JsonObject Message(string name, ProtoMessage message)
    {
        IReadOnlyList<ProtoField> fields = designed ? [.. message.Fields.GroupBy(field => field.Choice ?? "." + field.Name).Select(choice => choice.First())] : message.Fields;
        return new JsonObject
        {
            ["type"] = "object",
            ["required"] = Names(fields.Where(IsRequired).Select(field => field.JsonName)),
            ["properties"] = new JsonObject(fields.Select(field => (field.JsonName, Schema: Field(name, field))).Where(field => field.Schema is not null)
                .Select(field => KeyValuePair.Create(field.JsonName, (JsonNode?)field.Schema))),
            ["additionalProperties"] = false,
        };
    }

    private bool IsRequired(ProtoField field) =>
        field.Label == ProtoLabel.Required || (designed && (field.Label == ProtoLabel.Single || field.Choice is not null));

    private JsonObject? Field(string message, ProtoField field)
    {
        var value = Of(GrpcFileTypes.IsScalar(field.Type) ? field.Type : Named(types, message, field.Type)!);
        if (field.Label != ProtoLabel.Repeated)
        {
            return value;
        }

        return field.Keys is null
            ? new JsonObject { ["type"] = "array", ["items"] = value ?? [] }
            : new JsonObject { ["type"] = "object", ["additionalProperties"] = value ?? [] };
    }

    private JsonObject? OfGoogle(string name) => name switch
    {
        _ when Wrapped.TryGetValue(name, out var scalar) => Scalar(scalar),
        "Timestamp" => new JsonObject { ["type"] = "string", ["format"] = "date-time" },
        "Duration" => Text("^[1-9][0-9]{0,2}s$", @"^-?[0-9]{1,12}(\.[0-9]{1,9})?s$"),
        "Empty" => new JsonObject { ["type"] = "object", ["additionalProperties"] = false },
        "Struct" => new JsonObject { ["type"] = "object" },
        _ => Undescribed(),
    };

    private JsonObject? Scalar(string name) => name switch
    {
        "double" or "float" => new JsonObject { ["type"] = "number" },
        "int32" or "sint32" or "sfixed32" => Whole(int.MinValue, int.MaxValue),
        "uint32" or "fixed32" => Whole(uint.MinValue, uint.MaxValue),
        "int64" or "sint64" or "sfixed64" => Long("^-?[0-9]{1,19}$"),
        "uint64" or "fixed64" => Long("^[0-9]{1,20}$"),
        "bool" => new JsonObject { ["type"] = "boolean" },
        "string" => new JsonObject { ["type"] = "string" },
        _ => designed ? null : new JsonObject { ["type"] = "string", ["pattern"] = "^[A-Za-z0-9+/_-]*={0,2}$" },
    };

    private JsonObject? Undescribed() => designed ? null : [];

    private JsonObject Whole(long least, long most) =>
        designed ? new JsonObject { ["type"] = "integer" } : new JsonObject { ["type"] = "integer", ["minimum"] = least, ["maximum"] = most };

    /// <summary>A whole number of 64 bits: written as a text, and read as a number too.</summary>
    private JsonObject Long(string pattern)
    {
        var text = Text("^[1-9][0-9]{0,2}$", pattern);
        if (!designed)
        {
            text["type"] = Names(["string", "integer"]);
        }

        return text;
    }

    /// <summary>A text of that form, short when it is designed.</summary>
    private JsonObject Text(string shorter, string pattern) => new() { ["type"] = "string", ["pattern"] = designed ? shorter : pattern };

    private static JsonArray Names(IEnumerable<string> names) => new([.. names.Select(name => (JsonNode)name)]);
}
