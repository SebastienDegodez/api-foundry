using System.Text.Json.Nodes;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The example of a message to send, which the person replaces, written as protobuf writes it in JSON, never with a value of the traffic. A
/// field deprecated, of a message already crossed or whose type nobody holds is left out, and so are the fields of an exclusive choice but one.
/// </summary>
internal sealed class GrpcSample(GrpcCrossing types, ExampleAllowance allowance)
{
    /// <summary>The example of this type; none when nothing can be written of it, or once the allowance is spent.</summary>
    internal JsonNode? Of(string type)
    {
        if (!allowance.Takes())
        {
            return null;
        }

        return GrpcScalar.Is(type) ? GrpcScalar.Example(type) : GrpcWellKnown.Example(type) ?? OfDeclared(type);
    }

    private JsonNode? OfDeclared(string type) =>
        types.Example(type) is { } value ? JsonValue.Create(value) : types.Into(type, message => allowance.Within(() => FieldsOf(message)));

    private JsonObject FieldsOf(GrpcMessage message)
    {
        var (example, chosen) = (new JsonObject(), new HashSet<string>(StringComparer.Ordinal));
        foreach (var field in message.Members.Fields.Where(IsToGive).TakeWhile(_ => !allowance.IsExceeded()))
        {
            Give(example, field, chosen);
        }

        return example;
    }

    private static bool IsToGive(GrpcField field) => field.Occurrence().Label == GrpcLabel.Required || !field.Naming.Words.Deprecated;

    private void Give(JsonObject example, GrpcField field, HashSet<string> chosen)
    {
        var choice = field.Occurrence().Choice();
        if ((choice is null || !chosen.Contains(choice)) && Of(field) is { } value)
        {
            example[field.Naming.Name] = value;
            chosen.Add(choice ?? string.Empty);
        }
    }

    private JsonNode? Of(GrpcField field) => field.Occurrence() switch
    {
        { Label: GrpcLabel.Repeated } => allowance.Within(() => Of(field.Type()) is { } item ? new JsonArray(item) : null),
        { Label: GrpcLabel.Map, Of: { } key } => allowance.Within(() => Of(field.Type()) is { } value ? new JsonObject { [GrpcScalar.Key(key)] = value } : null),
        _ => Of(field.Type()),
    };
}
