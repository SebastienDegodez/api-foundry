using System.Globalization;
using System.Text.Json.Nodes;
using Json.Schema;
using Microsoft.OpenApi;

namespace Foundry.Infrastructure.Checks;

/// <summary>
/// A schema of the contract as a JSON Schema 2020-12 document, and what it refuses in a value (E5.5). Microsoft.OpenApi writes
/// the schema as OpenAPI 3.1 does, whatever the contract's version: a 3.0 <c>nullable</c> is a <c>null</c> type more, a 3.0
/// boolean <c>exclusiveMinimum</c> its bound. The schemas of the contract's components come along as <c>$defs</c>, every
/// <c>#/components/schemas/</c> reference pointing there, so a schema that contains itself stays a reference. Only the
/// annotations of a schema and its extensions are taken off, never the values of <c>enum</c>, <c>const</c> or
/// <c>default</c>, nor a property named like an annotation. A <c>oneOf</c> no alternative matches is explained by its closest
/// one (<see cref="SchemaErrors"/>); a <c>format</c> the validator knows is checked.
/// </summary>
internal sealed class ContractSchema
{
    private const string Draft202012 = "https://json-schema.org/draft/2020-12/schema";
    private const string Components = "#/components/schemas/";
    private const string Definitions = "$defs";

    private static readonly HashSet<string> Annotations = new(StringComparer.Ordinal)
    {
        "example", "examples", "description", "title", "xml", "externalDocs", "discriminator", "readOnly", "writeOnly",
        "deprecated", "nullable", "$schema", "$id", "$comment",
    };

    private static readonly HashSet<string> SchemaMaps = new(StringComparer.Ordinal) { "properties", "patternProperties", "definitions", Definitions, "dependentSchemas" };

    private static readonly HashSet<string> SchemaLists = new(StringComparer.Ordinal) { "allOf", "anyOf", "oneOf", "prefixItems" };

    private static readonly HashSet<string> Schemas = new(StringComparer.Ordinal)
    {
        "items", "additionalProperties", "not", "if", "then", "else", "contains", "propertyNames", "unevaluatedProperties",
        "unevaluatedItems", "additionalItems",
    };

    private readonly JsonObject tree;
    private readonly JsonSchema schema;

    private ContractSchema(JsonObject tree)
    {
        this.tree = tree;
        schema = SchemaErrors.Schema(tree.ToJsonString());
    }

    /// <summary>The root's schema, with the components of the contract it may refer to.</summary>
    internal static ContractSchema Of(OpenApiDocument api, IOpenApiSchema root)
    {
        var tree = Json(root) as JsonObject ?? [];
        var definitions = new JsonObject();
        foreach (var component in api.Components?.Schemas ?? new Dictionary<string, IOpenApiSchema>())
        {
            definitions[component.Key] = Json(component.Value);
        }

        tree.Remove(Definitions);
        tree[Definitions] = definitions;
        tree["$schema"] = Draft202012;
        return new ContractSchema(tree);
    }

    /// <summary>What the schema refuses in that value.</summary>
    internal IReadOnlyList<SchemaError> Violations(JsonNode? value) => SchemaErrors.Explained(schema, value, true);

    /// <summary>
    /// What the schema allows where an error points (<c>S, M, L</c> for an <c>enum</c>, <c>number</c> for a <c>type</c>,
    /// <c>0.01</c> for a <c>minimum</c>): the keyword's value, its list joined.
    /// </summary>
    internal string Allowed(SchemaError error) => Text(Keyword(error));

    /// <summary>The names a refusing <c>required</c> asks for and the object at its place lacks.</summary>
    internal IReadOnlyList<string> Missing(SchemaError error, JsonNode? document)
    {
        var instance = ValuePlace.Steps(error.InstanceLocation).Aggregate(document, Step) as JsonObject;
        return Keyword(error) is JsonArray names
            ? [.. names.Select(name => name?.ToString() ?? string.Empty).Where(name => instance is null || !instance.ContainsKey(name))]
            : [];
    }

    /// <summary>
    /// The value of the refusing keyword in the schema that holds it: the deepest schema along the error's schema location
    /// that has the keyword (the validator may append a step past it, as it does under <c>items</c>).
    /// </summary>
    private JsonNode? Keyword(SchemaError error)
    {
        var steps = ValuePlace.Steps(error.SchemaLocation);
        var path = new List<JsonNode?> { tree };
        foreach (var step in steps)
        {
            path.Add(Step(path[^1], step));
        }

        return path.AsEnumerable().Reverse().OfType<JsonObject>().FirstOrDefault(schema => schema.ContainsKey(error.Keyword))?[error.Keyword];
    }

    private static JsonNode? Step(JsonNode? node, string step) => node switch
    {
        JsonObject members => members[step],
        JsonArray items when int.TryParse(step, NumberStyles.None, CultureInfo.InvariantCulture, out var index) && index < items.Count => items[index],
        _ => null,
    };

    private static string Text(JsonNode? node) => node switch
    {
        null => string.Empty,
        JsonArray items => string.Join(", ", items.Select(Text)),
        JsonValue value when value.TryGetValue<decimal>(out var number) => number.ToString("G29", CultureInfo.InvariantCulture),
        JsonValue value => value.ToString(),
        _ => node.ToJsonString(),
    };

    private static JsonNode? Json(IOpenApiSchema schema)
    {
        using var text = new StringWriter(CultureInfo.InvariantCulture);
        schema.SerializeAsV31(new OpenApiJsonWriter(text));
        return Cleaned(JsonNode.Parse(text.ToString()));
    }

    /// <summary>Takes the annotations and extensions off a schema and off every schema it holds; points its references at <c>$defs</c>.</summary>
    private static JsonNode? Cleaned(JsonNode? node)
    {
        if (node is not JsonObject members)
        {
            return node;
        }

        foreach (var name in members.Select(member => member.Key).Where(name => Annotations.Contains(name) || name.StartsWith("x-", StringComparison.Ordinal)).ToList())
        {
            members.Remove(name);
        }

        if (members["$ref"] is JsonValue reference && reference.ToString() is { } target && target.StartsWith(Components, StringComparison.Ordinal))
        {
            members["$ref"] = "#/" + Definitions + "/" + target[Components.Length..];
        }

        foreach (var member in members.ToList())
        {
            Held(member.Key, member.Value);
        }

        return members;
    }

    private static void Held(string keyword, JsonNode? value)
    {
        if (SchemaMaps.Contains(keyword) && value is JsonObject map)
        {
            map.Select(member => member.Value).ToList().ForEach(child => Cleaned(child));
        }

        if ((SchemaLists.Contains(keyword) || Schemas.Contains(keyword)) && value is JsonArray list)
        {
            list.ToList().ForEach(child => Cleaned(child));
        }

        if (Schemas.Contains(keyword) && value is JsonObject single)
        {
            Cleaned(single);
        }
    }
}
