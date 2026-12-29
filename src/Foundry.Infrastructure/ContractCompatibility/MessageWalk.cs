using System.Text.Json.Nodes;
using Foundry.Application.ContractAudits.Published;
using Foundry.Infrastructure.AsyncApi;

namespace Foundry.Infrastructure.ContractCompatibility;

/// <summary>
/// One reading of the messages of an AsyncAPI document: what each says of itself, itself or by its traits, its content and its headers. A
/// content in another language than JSON Schema is told by that language alone; one in another file, or beyond the bounds of the fields, is
/// said unreadable: no field is made up.
/// </summary>
internal sealed class MessageWalk
{
    private const string Payload = "payload";
    private const string Headers = "headers";

    /// <summary>The longest name of a language kept as the contract writes it.</summary>
    private const int LongestLanguage = 100;

    private readonly EventDocument document;
    private readonly ReadingWeight weight;
    private readonly SchemaNodes nodes;
    private readonly SchemaFields fields;

    internal MessageWalk(EventDocument document, ReadingWeight weight, long budget)
    {
        this.document = document;
        this.weight = weight;
        nodes = new SchemaNodes(document.References);
        fields = new SchemaFields(new ShapeNodes(), nodes.Named, nodes.Named, budget);
    }

    /// <summary>A message, found where <paramref name="written"/> leads: named by itself, else by the reference to it, else by its place.</summary>
    internal DescribedMessage Message(JsonNode? written, string? place)
    {
        var parts = document.WithTraits(written);
        weight.Parts(1 + parts.Count);
        return new DescribedMessage(weight.Text(parts, "name") ?? NameOf(written, place), PayloadOf(parts))
        {
            Title = weight.Text(parts, "title"),
            Description = weight.Text(parts, "description", "summary"),
            ContentType = weight.Text([.. parts, document.Root], "contentType", "defaultContentType"),
            Headers = HeadersOf(parts),
        };
    }

    /// <summary>A parameter of an address: a text, which the third version describes in the parameter itself.</summary>
    internal DescribedField Parameter(string name, JsonNode? written)
    {
        weight.Parts(1);
        var parameter = nodes.Of(document.References.Target(written));
        var schema = document.IsThird ? parameter : nodes.Of(EventDocument.Member(document.References.Target(written), "schema"));
        var field = fields.Field(name, "path", schema, required: true, parameter);
        return field.Type.Kind is null ? field with { Type = field.Type with { Kind = "string" } } : field;
    }

    private static string? NameOf(JsonNode? written, string? place) => EventReferences.NameOf(written, place ?? string.Empty) is { Length: > 0 } name ? name : null;

    private DescribedContent PayloadOf(IReadOnlyList<JsonNode> parts) =>
        parts.FirstOrDefault(part => EventDocument.Member(part, Payload) is not null) is { } declaring
            ? Content(Payload, MessageSchema.OfContent(declaring, document.References))
            : DescribedContent.None;

    /// <summary>The headers the message and its traits declare, the first of a name kept.</summary>
    private DescribedContent? HeadersOf(IReadOnlyList<JsonNode> parts)
    {
        List<DescribedContent> declared = [.. parts.Where(part => EventDocument.Member(part, Headers) is not null).Select(part => Content("header", MessageSchema.OfHeaders(part, document.References)))];
        return declared.Count == 0 ? null : declared[0] with
        {
            Fields = [.. declared.SelectMany(headers => headers.Fields).DistinctBy(field => field.Name)],
            Readable = declared.TrueForAll(headers => headers.Readable),
        };
    }

    private DescribedContent Content(string place, MessageSchema schema)
    {
        if (schema.Language is not SchemaLanguage.Json)
        {
            return DescribedContent.None with { Format = LanguageOf(schema) };
        }

        var unread = DescribedContent.None with { Readable = false };
        try
        {
            var node = nodes.Of(schema.Node);
            return node is not null && fields.AreWhollyHere(node) ? new DescribedContent(fields.TypeOf(node), fields.OfContent(place, node)) : unread;
        }
        catch (ContractNotReadableException)
        {
            return unread;
        }
    }

    private static string LanguageOf(MessageSchema schema) => schema switch
    {
        { Language: SchemaLanguage.Avro } => "Avro",
        { Format: { } written } when written.Contains("protobuf", StringComparison.OrdinalIgnoreCase) => "Protobuf",
        { Format: { Length: > LongestLanguage } endless } => endless[..LongestLanguage],
        _ => schema.Format!,
    };
}
