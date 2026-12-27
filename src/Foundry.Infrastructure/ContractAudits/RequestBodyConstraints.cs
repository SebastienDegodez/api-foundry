namespace Foundry.Infrastructure.ContractAudits;

/// <summary>
/// Whether the request body of an operation has a schema with constraints (E1.9): required fields, a format, a pattern, an
/// enumeration or a constant, a bound on a number, a text, a list or an object. A format that only tells how the content
/// is encoded (<c>binary</c>, <c>byte</c>: an uploaded file, a base64 text) bounds nothing a server would refuse. Follows the local <c>$ref</c> of the body
/// and of its schemas (<c>#/components/requestBodies/…</c>, <c>#/components/schemas/…</c>) into properties, items,
/// compositions and additional properties; each node once for the whole document.
/// </summary>
internal sealed class RequestBodyConstraints(LocalReferences references)
{
    private static readonly string[] Keywords =
    [
        "pattern", "enum", "const", "multipleOf", "minimum", "maximum", "exclusiveMinimum", "exclusiveMaximum",
        "minLength", "maxLength", "minItems", "maxItems", "minProperties", "maxProperties",
    ];

    /// <summary>The formats that tell how a content is encoded, not what it may hold.</summary>
    private static readonly string[] Encodings = ["binary", "byte"];

    private static readonly string[] Compositions = ["allOf", "oneOf", "anyOf"];

    private readonly SchemaSearch search = new(Bounded, schema => LeadsTo(schema, references));

    public bool Constrain(YamlMapping operation) => search.Finds(Nodes.Value(operation, "requestBody"));

    /// <summary>What a reference writes beside its <c>$ref</c> says nothing.</summary>
    private static bool Bounded(YamlMapping schema) =>
        Nodes.Value(schema, "$ref") is null
        && (Nodes.Items(Nodes.Value(schema, "required")).Count > 0
            || Keywords.Any(keyword => Nodes.Value(schema, keyword) is not null)
            || Nodes.Scalar(Nodes.Value(schema, "format")) is { } format && !Encodings.Contains(format, StringComparer.Ordinal));

    /// <summary>The target of a reference; else the schemas of a body's media types, or those a schema holds.</summary>
    private static IEnumerable<YamlNode?> LeadsTo(YamlMapping schema, LocalReferences references)
    {
        if (Nodes.Value(schema, "$ref") is not null)
        {
            return [references.Target(schema)];
        }
        var media = Values(schema, "content").Select(Nodes.Mapping).OfType<YamlMapping>().Select(type => Nodes.Value(type, "schema"));
        var composed = Compositions.SelectMany(composition => Nodes.Items(Nodes.Value(schema, composition)));
        return [.. media, .. Values(schema, "properties"), .. composed, Nodes.Value(schema, "items"), Nodes.Value(schema, "additionalProperties")];
    }

    private static IEnumerable<YamlNode> Values(YamlMapping owner, string key) =>
        Nodes.Mapping(Nodes.Value(owner, key))?.Entries.Select(entry => entry.Value) ?? [];
}
