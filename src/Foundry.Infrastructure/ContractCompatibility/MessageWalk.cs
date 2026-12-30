using System.Text.Json.Nodes;
using Foundry.Application.ContractAudits.Published;
using Foundry.Infrastructure.AsyncApi;

namespace Foundry.Infrastructure.ContractCompatibility;

/// <summary>
/// One reading of the messages of an AsyncAPI document: what each says of itself, itself or by its traits, its content and its headers. A
/// content in another language than JSON Schema is told by that language alone; one the contract does not hold, or beyond the bounds of the fields, is
/// said unreadable: no field is made up.
/// </summary>
internal sealed class MessageWalk
{
    private const string Payload = "payload";
    private const string Headers = "headers";

    /// <summary>The longest name of a language kept as the contract writes it.</summary>
    private const int LongestLanguage = 100;

    /// <summary>A content the contract places elsewhere, or beyond the bounds.</summary>
    private static readonly DescribedContent Unread = DescribedContent.None with { Readable = false };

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
        if (document.References.IsUnresolved(written))
        {
            return new DescribedMessage(weight.Kept(NameOf(written, place)), Unread);
        }

        return new DescribedMessage(weight.Text(parts, "name") ?? weight.Kept(NameOf(written, place)), PayloadOf(parts))
        {
            Title = weight.Text(parts, "title"),
            Description = weight.Text(parts, "description", "summary"),
            ContentType = weight.Text([.. parts, document.Root], "contentType", "defaultContentType"),
            Headers = HeadersOf(parts, document.HasTraitElsewhere(written)),
            ExampleNames = ExampleNamesOf(parts),
        };
    }

    /// <summary>The names of the examples of a message, by which Microcks names those it imports.</summary>
    private List<string> ExampleNamesOf(IReadOnlyList<JsonNode> parts)
    {
        List<string> names = [.. parts.SelectMany(part => EventDocument.Elements(EventDocument.Member(part, "examples"))).Select(example => EventDocument.Words(example, "name")).OfType<string>()];
        weight.Parts(names.Count);
        return names.ConvertAll(name => weight.Kept(name));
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

    /// <summary>The headers the message and its traits declare, the first of a name kept; not wholly read when a trait, which may declare some, is elsewhere.</summary>
    private DescribedContent? HeadersOf(IReadOnlyList<JsonNode> parts, bool traitElsewhere)
    {
        List<DescribedContent> declared = [.. parts.Where(part => EventDocument.Member(part, Headers) is not null).Select(part => Content("header", MessageSchema.OfHeaders(part, document.References)))];
        if (traitElsewhere)
        {
            declared.Add(Unread);
        }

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
            return DescribedContent.None with { Format = weight.Kept(LanguageOf(schema)) };
        }

        try
        {
            var node = nodes.Of(schema.Node);
            return node is not null && fields.AreWhollyHere(node) ? new DescribedContent(Weighed(fields.TypeOf(node)), fields.OfContent(place, node)) : Unread;
        }
        catch (ContractNotReadableException)
        {
            return Unread;
        }
    }

    /// <summary>The type of a content, counted: the fields count only their own.</summary>
    private DescribedType Weighed(DescribedType type)
    {
        foreach (var text in (string?[])[type.Kind, type.Items, type.Format, type.Unit])
        {
            weight.Kept(text);
        }

        return type;
    }

    /// <summary>The language of a content Foundry does not read, as a person names it.</summary>
    internal static string LanguageOf(MessageSchema schema) => schema switch
    {
        { Language: SchemaLanguage.Avro } => "Avro",
        { Format: { } written } when written.Contains("protobuf", StringComparison.OrdinalIgnoreCase) => "Protobuf",
        { Format: { Length: > LongestLanguage } endless } => endless[..LongestLanguage],
        _ => schema.Format!,
    };
}
