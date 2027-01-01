using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Foundry.Domain.Design;
using Foundry.Infrastructure.ContractCompatibility;

namespace Foundry.Infrastructure.Grpc;

/// <summary>
/// What protobuf sends of a message written in JSON, as the dispatcher of Microcks reads it: a field that holds one value it does not tell from none is
/// not sent with its value by default, nor is an empty list or map, and a number of an enumeration comes under the first of its names.
/// </summary>
internal sealed class GrpcOnTheWire(GrpcFileTypes types)
{
    internal ExampleValue Of(string message, ExampleValue written) =>
        JsonNode.Parse(written.Json) is JsonObject given ? new ExampleValue(Sent(message, given).ToJsonString()) : written;

    private JsonObject Sent(string name, JsonObject given)
    {
        if (types.Message(name) is not { } message)
        {
            return given.DeepClone().AsObject();
        }

        var fields = message.Fields.ToDictionary(field => field.JsonName, StringComparer.Ordinal);
        return new JsonObject(given.Where(member => member.Value is not null)
            .Select(member => fields.TryGetValue(member.Key, out var field) ? KeyValuePair.Create(member.Key, Sent(name, field, member.Value!)) : member)
            .Where(member => member.Value is not null).Select(member => KeyValuePair.Create(member.Key, member.Value?.DeepClone())));
    }

    /// <summary>The value of a field as it is sent; none when it is not.</summary>
    private JsonNode? Sent(string message, ProtoField field, JsonNode value)
    {
        if (field.Label == ProtoLabel.Repeated)
        {
            return value is JsonArray { Count: 0 } or JsonObject { Count: 0 } ? null : value;
        }

        var type = GrpcFileTypes.IsScalar(field.Type) ? field.Type : GrpcSchemas.Named(types, message, field.Type)!;
        if (value is JsonObject held)
        {
            return Sent(type, held);
        }

        var tellsNone = field.Label == ProtoLabel.Single && field.Choice is null;
        if (types.Enumeration(type) is { } enumeration)
        {
            // A person may write the number of a value instead of its name: the mock receives the name all the same.
            var written = value.ToString();
            var number = enumeration.Values.FirstOrDefault(known => known.Name == written || known.Number.ToString(CultureInfo.InvariantCulture) == written)?.Number;
            return tellsNone && number == 0 ? null : enumeration.Values.FirstOrDefault(known => known.Number == number)?.Name ?? value;
        }

        return tellsNone && IsByDefault(type, value.ToString()) ? null : value;
    }

    private static bool IsByDefault(string type, string text) => type switch
    {
        "string" or "bytes" => text.Length == 0,
        "bool" => text == "false",
        _ => GrpcFileTypes.IsScalar(type) && double.TryParse(text, CultureInfo.InvariantCulture, out var number) && number == 0,
    };
}
