namespace Foundry.Infrastructure.ContractAudits;

/// <summary>
/// Whether the request body of an operation has a schema with constraints (E1.9): required fields, a format, a pattern, an
/// enumeration or a constant, a bound on a number, a text, a list or an object. A format that only tells how the content
/// is encoded (<c>binary</c>, <c>byte</c>: an uploaded file, a base64 text) bounds nothing a server would refuse. Follows the local <c>$ref</c> of the body
/// and of its schemas (<c>#/components/requestBodies/…</c>, <c>#/components/schemas/…</c>) into properties, items,
/// compositions and additional properties; each node once, so a recursive schema or a shared one is read once.
/// </summary>
internal sealed class RequestBodyConstraints(YamlMapping root)
{
    private static readonly string[] Keywords =
    [
        "pattern", "enum", "const", "multipleOf", "minimum", "maximum", "exclusiveMinimum", "exclusiveMaximum",
        "minLength", "maxLength", "minItems", "maxItems", "minProperties", "maxProperties",
    ];

    /// <summary>The formats that tell how a content is encoded, not what it may hold.</summary>
    private static readonly string[] Encodings = ["binary", "byte"];

    private static readonly string[] Compositions = ["allOf", "oneOf", "anyOf"];

    private readonly HashSet<YamlNode> seen = new(ReferenceEqualityComparer.Instance);

    public bool Constrain(YamlMapping operation) =>
        Resolved(Nodes.Value(operation, "requestBody")) is { } body
        && Nodes.Mapping(Nodes.Value(body, "content")) is { } content
        && content.Entries.Select(media => Nodes.Mapping(media.Value)).OfType<YamlMapping>().Any(media => Constrained(Nodes.Value(media, "schema")));

    private bool Constrained(YamlNode? node)
    {
        var schema = Resolved(node);
        if (schema is null || !seen.Add(schema))
        {
            return false;
        }
        var constrained = Nodes.Items(Nodes.Value(schema, "required")).Count > 0
            || Keywords.Any(keyword => Nodes.Value(schema, keyword) is not null)
            || Nodes.Scalar(Nodes.Value(schema, "format")) is { } format && !Encodings.Contains(format, StringComparer.Ordinal);
        return constrained || Children(schema).Any(Constrained);
    }

    private static IEnumerable<YamlNode> Children(YamlMapping schema)
    {
        var properties = Nodes.Mapping(Nodes.Value(schema, "properties"))?.Entries.Select(property => property.Value) ?? [];
        var composed = Compositions.SelectMany(composition => Nodes.Items(Nodes.Value(schema, composition)));
        var single = new[] { Nodes.Value(schema, "items"), Nodes.Value(schema, "additionalProperties") }.OfType<YamlNode>();
        return properties.Concat(composed).Concat(single);
    }

    /// <summary>The mapping a node is, or the one its local <c>$ref</c> points to, followed as long as it is a reference; none otherwise.</summary>
    private YamlMapping? Resolved(YamlNode? node)
    {
        var mapping = Nodes.Mapping(node);
        var visited = new HashSet<YamlNode>(ReferenceEqualityComparer.Instance);
        while (mapping is not null && Nodes.Scalar(Nodes.Value(mapping, "$ref")) is { } pointer && visited.Add(mapping))
        {
            mapping = Pointed(pointer);
        }
        return mapping;
    }

    /// <summary><c>#/components/schemas/Pastry</c> in the document; none for a pointer outside it or to nothing.</summary>
    private YamlMapping? Pointed(string pointer)
    {
        if (!pointer.StartsWith("#/", StringComparison.Ordinal))
        {
            return null;
        }
        YamlNode? node = root;
        foreach (var token in pointer[2..].Split('/'))
        {
            var key = token.Replace("~1", "/", StringComparison.Ordinal).Replace("~0", "~", StringComparison.Ordinal);
            node = Nodes.Mapping(node) is { } mapping ? Nodes.Value(mapping, key) : null;
        }
        return Nodes.Mapping(node);
    }
}
