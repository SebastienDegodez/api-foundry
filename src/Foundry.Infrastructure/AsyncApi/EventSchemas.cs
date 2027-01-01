using System.Text.Json;
using System.Text.Json.Nodes;
using Foundry.Domain.Design;
using Foundry.Infrastructure.OpenApi;

namespace Foundry.Infrastructure.AsyncApi;

/// <summary>
/// The schemas of an AsyncAPI document as the components of an OpenAPI 3.1 one, so that the reader of REST contracts reads them as
/// its own, within its limits. A schema becomes one component however many parts refer to it, so what is written grows as the
/// document does. A schema that leads to another document, to nothing, or to another language than JSON Schema is told as
/// untold, and so is each that leads to it. What OpenAPI 3.1 writes otherwise is written its way: a boolean schema, a
/// tuple, a constant, the older place of the shared schemas.
/// </summary>
internal sealed class EventSchemas(EventReferences references)
{
    private const string Place = "#/components/schemas/";

    private static readonly HashSet<string> MapsOfSchemas = new(StringComparer.Ordinal) { "properties", "patternProperties", "dependentSchemas" };
    private static readonly HashSet<string> ListsOfSchemas = new(StringComparer.Ordinal) { "allOf", "anyOf", "oneOf", "prefixItems" };
    private static readonly HashSet<string> Schemas = new(StringComparer.Ordinal) { "not", "if", "then", "else", "contains", "propertyNames" };

    /// <summary>What is kept as it is: the constraints and the data of a schema. Any other keyword says nothing the examples need.</summary>
    private static readonly HashSet<string> Kept = new(StringComparer.Ordinal)
    {
        "type", "format", "enum", "default", "example", "examples", "minimum", "maximum", "exclusiveMinimum", "exclusiveMaximum", "multipleOf",
        "minLength", "maxLength", "pattern", "minItems", "maxItems", "uniqueItems", "minContains", "maxContains", "minProperties", "maxProperties",
        "required", "dependentRequired",
    };

    private readonly Dictionary<JsonNode, EventSchema> known = new(ReferenceEqualityComparer.Instance);
    private readonly List<EventSchema> written = [];
    private int spent;

    /// <summary>The component this schema is, written once the document is: see <see cref="Complete"/>.</summary>
    internal EventSchema Of(JsonNode node)
    {
        if (!known.TryGetValue(node, out var schema))
        {
            Spend();
            schema = known[node] = new EventSchema("s" + written.Count, node);
            written.Add(schema);
        }

        return schema;
    }

    /// <summary>The reference of a part of the document to this component.</summary>
    internal static JsonObject Reference(EventSchema schema) => new() { ["$ref"] = Place + schema.Name };

    /// <summary>Counts one part more of what is written; a document that makes it grow without end is refused.</summary>
    internal void Spend()
    {
        if (++spent > ReadingLimits.MappedSchemas)
        {
            throw new TooManyPartsException();
        }
    }

    /// <summary>Writes each component, those they lead to included, then tells which lead to one the contract does not tell.</summary>
    internal JsonObject Complete()
    {
        for (var index = 0; index < written.Count; index++)
        {
            Write(written[index]);
        }

        var untold = new Queue<EventSchema>(written.Where(schema => schema.Untold is not null));
        while (untold.TryDequeue(out var schema))
        {
            foreach (var user in schema.Users.Where(user => user.Untold is null))
            {
                user.Untold = schema.Untold;
                untold.Enqueue(user);
            }
        }

        return new JsonObject(written.Where(schema => schema.Untold is null).Select(schema => KeyValuePair.Create(schema.Name, schema.Written)));
    }

    private void Write(EventSchema schema)
    {
        try
        {
            schema.Written = Translated(schema.Node, schema);
        }
        catch (UntoldException untold)
        {
            schema.Untold = untold.Reason;
        }
    }

    private JsonNode Translated(JsonNode? node, EventSchema user)
    {
        Spend();
        if (node is JsonValue value && value.GetValueKind() is JsonValueKind.False)
        {
            return new JsonObject { ["not"] = new JsonObject() };
        }

        if (EventReferences.Of(node) is not null)
        {
            var named = Of(references.Target(node) ?? throw new UntoldException(GapReason.ContentElsewhere));
            named.Users.Add(user);
            return Reference(named);
        }

        if (EventDocument.Words(node, "schemaFormat") is not null)
        {
            var schema = MessageSchema.Of(node, null);
            return schema.Language is SchemaLanguage.Json ? Translated(schema.Node, user) : throw new UntoldException(GapReason.ContentNotJson);
        }

        var copy = new JsonObject();
        foreach (var (keyword, said) in EventDocument.Members(node))
        {
            Translate(copy, keyword, said, user);
        }

        return copy;
    }

    private void Translate(JsonObject copy, string keyword, JsonNode? said, EventSchema user)
    {
        switch (keyword)
        {
            case "enum" when copy.ContainsKey(keyword):
                return;
            case var _ when Kept.Contains(keyword):
                copy[keyword] = said?.DeepClone();
                return;
            case "const":
                copy["enum"] = new JsonArray(said?.DeepClone());
                return;
            case var _ when MapsOfSchemas.Contains(keyword):
                copy[keyword] = new JsonObject(EventDocument.Members(said).Select(member => KeyValuePair.Create(member.Key, (JsonNode?)Translated(member.Value, user))));
                return;
            case var _ when ListsOfSchemas.Contains(keyword):
                copy[keyword] = Each(said, user);
                return;
            case "items" when said is JsonArray:
                copy["prefixItems"] = Each(said, user);
                return;
            case "items":
            case var _ when Schemas.Contains(keyword):
                copy[keyword] = Translated(said, user);
                return;
            case "additionalProperties":
                copy[keyword] = said is JsonObject ? Translated(said, user) : said?.DeepClone();
                return;
            default:
                return;
        }
    }

    private JsonArray Each(JsonNode? schemas, EventSchema user) => new([.. EventDocument.Elements(schemas).Select(schema => Translated(schema, user))]);

    /// <summary>A schema the contract does not tell: for this reason, none of its values can be designed.</summary>
    private sealed class UntoldException(GapReason reason) : Exception
    {
        internal GapReason Reason { get; } = reason;
    }

    internal sealed class TooManyPartsException : Exception
    {
    }
}

/// <summary>A schema of an AsyncAPI document as a component of the OpenAPI one, those that lead to it, and why it is not told when it is not.</summary>
internal sealed class EventSchema(string name, JsonNode node)
{
    internal string Name { get; } = name;

    internal JsonNode Node { get; } = node;

    internal List<EventSchema> Users { get; } = [];

    internal JsonNode? Written { get; set; }

    internal GapReason? Untold { get; set; }
}
