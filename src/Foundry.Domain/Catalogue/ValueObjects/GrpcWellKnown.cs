using System.Text.Json.Nodes;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The types Google gives every <c>.proto</c> file: known by their name, so that no page opens their fields, and written in JSON each in its
/// own way (a date for a <c>Timestamp</c>, never its seconds and its nanoseconds).
/// </summary>
public static class GrpcWellKnown
{
    private const string Package = ".google.protobuf.";

    /// <summary>An example of each; none for <c>Any</c>, which holds a message the file does not name.</summary>
    private static readonly Dictionary<string, Func<JsonNode?>> Examples = new(StringComparer.Ordinal)
    {
        ["Timestamp"] = () => JsonValue.Create("2026-01-01T00:00:00Z"),
        ["Duration"] = () => JsonValue.Create("1s"),
        ["FieldMask"] = () => JsonValue.Create(string.Empty),
        ["Empty"] = () => new JsonObject(),
        ["Struct"] = () => new JsonObject(),
        ["Value"] = () => JsonValue.Create("string"),
        ["ListValue"] = () => new JsonArray(),
        ["Any"] = () => null,
        ["NullValue"] = () => null,
        ["DoubleValue"] = () => GrpcScalar.Example("double"),
        ["FloatValue"] = () => GrpcScalar.Example("float"),
        ["Int64Value"] = () => GrpcScalar.Example("int64"),
        ["UInt64Value"] = () => GrpcScalar.Example("uint64"),
        ["Int32Value"] = () => GrpcScalar.Example("int32"),
        ["UInt32Value"] = () => GrpcScalar.Example("uint32"),
        ["BoolValue"] = () => GrpcScalar.Example("bool"),
        ["StringValue"] = () => GrpcScalar.Example("string"),
        ["BytesValue"] = () => GrpcScalar.Example("bytes"),
    };

    /// <summary>Whether Google gives the type of this full name (<c>.google.protobuf.Timestamp</c>).</summary>
    public static bool Is(string type) => ExampleOf(type) is not null;

    /// <summary>The example of the type of this full name; none for another type.</summary>
    internal static JsonNode? Example(string type) => ExampleOf(type)?.Invoke();

    private static Func<JsonNode?>? ExampleOf(string type) =>
        type.StartsWith(Package, StringComparison.Ordinal) ? Examples.GetValueOrDefault(type[Package.Length..]) : null;
}
