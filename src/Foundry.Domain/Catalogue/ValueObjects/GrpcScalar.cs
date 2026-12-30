using System.Text.Json.Nodes;

namespace Foundry.Domain.Catalogue;

/// <summary>The scalars of a <c>.proto</c> file, written in JSON as protobuf does: a number of 64 bits as a text, bytes in base 64.</summary>
public static class GrpcScalar
{
    /// <summary>Whether this names a scalar: a message and an enumeration are named after a dot.</summary>
    public static bool Is(string type)
    {
        ArgumentNullException.ThrowIfNull(type);
        return !type.StartsWith('.');
    }

    /// <summary>An example of the scalar.</summary>
    internal static JsonNode Example(string scalar) => scalar switch
    {
        "bool" => JsonValue.Create(true),
        "double" or "float" => JsonValue.Create(1.5),
        "int32" or "uint32" or "sint32" or "fixed32" or "sfixed32" => JsonValue.Create(1),
        "int64" or "uint64" or "sint64" or "fixed64" or "sfixed64" => JsonValue.Create("1"),
        "bytes" => JsonValue.Create("Ynl0ZXM="),
        _ => JsonValue.Create("string"),
    };

    /// <summary>An example of a key of a map, always a text in JSON.</summary>
    internal static string Key(string scalar) => scalar switch
    {
        "string" => "string",
        "bool" => "true",
        _ => "1",
    };
}
