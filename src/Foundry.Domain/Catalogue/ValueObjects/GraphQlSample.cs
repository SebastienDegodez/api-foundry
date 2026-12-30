using System.Text.Json.Nodes;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The example of a value to send, which the person replaces: the default value of the schema, else the first value of an enumeration, else a
/// value of the type, never one of the traffic. An input type gives the fields the schema requires and those that are values, unless deprecated; one already
/// crossed is not given again, and a list of it is empty.
/// </summary>
internal sealed class GraphQlSample(GraphQlTypes types, ExampleAllowance allowance)
{
    /// <summary>The example of an argument, or of a field of an input type; none once the allowance is spent.</summary>
    internal JsonNode? Of(GraphQlField given, GraphQlTrail trail)
    {
        if (!allowance.Takes())
        {
            return null;
        }

        return given.Meaning().Default is { } written && new GraphQlDefault(written) is var value && value.IsSingle() ? value.InJson() : Of(given, given.Type(), trail);
    }

    private JsonNode? Of(GraphQlField given, GraphQlTypeReference reference, GraphQlTrail trail)
    {
        if (reference.IsList())
        {
            return allowance.Within(() => Of(given, reference.OfItem(), trail) is { } item ? new JsonArray(item) : new JsonArray());
        }

        return types.Of(given) is { } type ? Of(given, type, trail) : Scalar(string.Empty);
    }

    private JsonNode? Of(GraphQlField given, GraphQlType type, GraphQlTrail trail) => type.Kind() switch
    {
        GraphQlKind.Enum => JsonValue.Create(ValueOf(type)),
        GraphQlKind.Input or GraphQlKind.OneOfInput => trail.HasCrossed(type) ? null : allowance.Within(() => FieldsOf(type, trail.Into(given, type))),
        _ => Scalar(type.Name()),
    };

    private static string? ValueOf(GraphQlType enumeration) => enumeration.Names().OrderBy(name => name.Words.IsDeprecated()).Select(name => name.Value).FirstOrDefault();

    private JsonObject FieldsOf(GraphQlType type, GraphQlTrail trail)
    {
        var given = type.Fields().Where(field => field.HasToBeGiven() || (!field.IsDeprecated() && types.GivesLeaf(field)));
        var fields = type.Kind() == GraphQlKind.OneOfInput ? given.Concat(type.Fields().OrderBy(field => field.IsDeprecated())).Take(1) : given;
        var example = new JsonObject();
        foreach (var field in fields.TakeWhile(_ => !allowance.IsExceeded()))
        {
            example[field.Name()] = Of(field, trail);
        }

        return example;
    }

    /// <summary>An example of the scalar of that name; a text for one the schema declares, whose form it does not say.</summary>
    private static JsonValue Scalar(string name) => name switch
    {
        "Int" => JsonValue.Create(1),
        "Float" => JsonValue.Create(1.5),
        "Boolean" => JsonValue.Create(true),
        "ID" => JsonValue.Create("id"),
        _ => JsonValue.Create("string"),
    };
}
