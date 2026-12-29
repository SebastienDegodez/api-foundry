using System.Text.Json.Nodes;
using Foundry.Domain.ContractScores.Contract;
using Foundry.Infrastructure.AsyncApi;

namespace Foundry.Infrastructure.ContractScores.Contract;

/// <summary>
/// The fields of the contents and of the headers of an AsyncAPI document, each read where it is declared, a shared schema once,
/// used or not: the walk follows no reference. A schema is read when it is a JSON Schema or an Avro one; the fields of another
/// language are not known.
/// </summary>
internal sealed class DeclaredEventFields
{
    /// <summary>How deep a schema is read: no real contract goes further.</summary>
    internal const int Depth = 32;

    /// <summary>Nothing is said of the permitted values: no criterion of this grid judges them.</summary>
    private static readonly FieldSchema Unread = new(new SchemaKeywords(new SchemaType(null, null), new HashSet<string>()), null);

    /// <summary>The keywords of JSON Schema that hold schemas by name, then those that hold a list of them.</summary>
    private static readonly string[] Maps = ["properties", "patternProperties", "definitions", "$defs"];
    private static readonly string[] Lists = ["allOf", "anyOf", "oneOf"];

    private readonly List<ContractField> found = [];
    private readonly EventReferences references;

    private DeclaredEventFields(EventReferences references) => this.references = references;

    internal static ContractFields Of(EventDocument document, DeclaredRoutes routes)
    {
        var fields = new DeclaredEventFields(document.References);
        foreach (var (name, schema) in document.Components("schemas"))
        {
            fields.Schema(name, schema, null);
        }

        var shared = document.Components("messages").Concat(document.Components("messageTraits")).Select(part => (part.Key, Node: part.Value));
        var used = routes.Messages.Select(message => (message.Place.Owner, message.Node));
        foreach (var (name, message) in shared.Concat(used).Where(part => part.Node is not null && EventReferences.Of(part.Node) is null).DistinctBy(part => part.Node, ReferenceEqualityComparer.Instance))
        {
            fields.Schema(name, EventDocument.Member(message, "payload"), EventDocument.Words(message, "schemaFormat"));
            fields.Schema(name, EventDocument.Member(message, "headers"), null);
        }

        return new ContractFields(fields.found, []);
    }

    private void Schema(string owner, JsonNode? declared, string? format)
    {
        var schema = MessageSchema.Of(declared, format);
        switch (schema.Language)
        {
            case SchemaLanguage.Json:
                Json(owner, schema.Node, Depth);
                break;
            case SchemaLanguage.Avro:
                Avro(owner, schema.Node, Depth);
                break;
        }
    }

    /// <summary>The fields a JSON Schema declares itself, at every depth; those of a schema it refers to are read where that one is declared.</summary>
    private void Json(string owner, JsonNode? schema, int depth)
    {
        if (depth == 0 || schema is not JsonObject written || EventReferences.Of(schema) is not null)
        {
            return;
        }

        foreach (var (name, field) in EventDocument.Members(written["properties"]))
        {
            Add(owner, name, EventDocument.Words(field, "description") ?? EventDocument.Words(references.Target(field), "description"));
        }

        IEnumerable<JsonNode?> maps = Maps.SelectMany(map => EventDocument.Members(written[map]).Select(member => member.Value));
        IEnumerable<JsonNode?> lists = Lists.SelectMany(list => EventDocument.Elements(written[list]));
        foreach (var part in maps.Concat(lists).Append(written["items"]).Append(written["additionalProperties"]))
        {
            Json(owner, part, depth - 1);
        }
    }

    /// <summary>The fields an Avro schema declares itself, at every depth, each described by its <c>doc</c>.</summary>
    private void Avro(string owner, JsonNode? schema, int depth)
    {
        if (depth == 0 || schema is not (JsonObject or JsonArray))
        {
            return;
        }

        foreach (var choice in EventDocument.Elements(schema))
        {
            Avro(owner, choice, depth - 1);
        }

        foreach (var field in EventDocument.Elements(EventDocument.Member(schema, "fields")))
        {
            Add(owner, EventDocument.Words(field, "name") ?? string.Empty, EventDocument.Words(field, "doc"));
            Avro(owner, EventDocument.Member(field, "type"), depth - 1);
        }

        foreach (var part in new[] { "items", "values", "type" })
        {
            Avro(owner, EventDocument.Member(schema, part), depth - 1);
        }
    }

    private void Add(string owner, string name, string? description) =>
        found.Add(new ContractField(new FieldWording(new FieldName(name, new ContractPlace(owner, name)), description is not null), Unread));
}
