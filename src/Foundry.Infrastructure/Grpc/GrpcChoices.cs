using System.Globalization;
using System.Text.Json.Nodes;
using Foundry.Infrastructure.ContractCompatibility;

namespace Foundry.Infrastructure.Grpc;

/// <summary>
/// The exclusive choices of a message (<c>oneof</c>): the mock refuses one that gives two of their members. They are read in the message rather than
/// written in its schema, whose refusal would name no field.
/// </summary>
internal sealed class GrpcChoices(GrpcFileTypes types)
{
    /// <summary>The place of every member given after another of the same choice, at any depth.</summary>
    internal IEnumerable<string> GivenAgain(string type, JsonNode? value)
    {
        if (types.Message(type) is not { } message || value is not JsonObject given)
        {
            return [];
        }

        var fields = message.Fields.Where(field => given.ContainsKey(field.JsonName)).ToList();
        return fields.Where(field => field.Choice is not null).GroupBy(field => field.Choice).SelectMany(choice => choice.Skip(1)).Select(field => field.JsonName)
            .Concat(fields.Where(field => !GrpcFileTypes.IsScalar(field.Type)).SelectMany(field => Values(field, given[field.JsonName])
                .SelectMany(held => GivenAgain(GrpcSchemas.Named(types, type, field.Type)!, held.Value).Select(place => field.JsonName + held.At + "." + place))));
    }

    /// <summary>The messages a field gives, each with its place in it.</summary>
    private static IEnumerable<(string At, JsonNode? Value)> Values(ProtoField field, JsonNode? value) => value switch
    {
        JsonArray items => items.Select((item, rank) => (string.Create(CultureInfo.InvariantCulture, $"[{rank}]"), item)),
        JsonObject entries when field.Keys is not null => entries.Select(entry => ("." + entry.Key, entry.Value)),
        _ => [(string.Empty, value)],
    };
}
