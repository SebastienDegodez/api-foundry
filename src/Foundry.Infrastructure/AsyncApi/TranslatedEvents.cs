using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.OpenApi;
using Foundry.Infrastructure.Yaml;
using YamlDotNet.RepresentationModel;

namespace Foundry.Infrastructure.AsyncApi;

/// <summary>
/// The messages of an AsyncAPI contract, each told as the request of an operation of an OpenAPI 3.1 document: its content as the
/// body, its headers as the headers. The reader, the checks and the editor of the REST examples then work on it as they are: no
/// second engine. A message the mock of Microcks would not send, or whose content the contract does not tell as JSON Schema,
/// is no operation of that document and says why.
/// </summary>
internal sealed class TranslatedEvents
{
    /// <summary>The longest name of a message: the names of its examples hold it.</summary>
    private const int LongestName = 100;

    private const string Marker = "asyncapi";

    private readonly EventDocument document;
    private readonly EventSchemas schemas;
    private readonly List<TranslatedMessage> messages = [];

    private TranslatedEvents(EventDocument document)
    {
        this.document = document;
        schemas = new EventSchemas(document.References);
        foreach (var operation in new EventOperations(document).All().Where(operation => operation.IsSaid))
        {
            Add(operation);
        }

        OpenApi = Written(schemas.Complete());
    }

    /// <summary>The messages, in the order of the contract; one without name for an operation that carries none.</summary>
    internal IReadOnlyList<TranslatedMessage> Messages => messages;

    /// <summary>The OpenAPI document whose operations are the messages that have a <see cref="TranslatedMessage.Request"/>.</summary>
    internal string OpenApi { get; }

    /// <summary>The messages of this text; none when it is no AsyncAPI 2.x or 3.x document, or one beyond the limits.</summary>
    internal static TranslatedEvents? Of(string content)
    {
        try
        {
            return DocumentOf(content) is { } document ? new TranslatedEvents(document) : null;
        }
        catch (EventSchemas.TooManyPartsException)
        {
            return null;
        }
    }

    /// <summary>Whether this text is an AsyncAPI 2.x or 3.x document.</summary>
    internal static bool IsWrittenIn(string content) => DocumentOf(content) is not null;

    private static EventDocument? DocumentOf(string content) => content.Contains(Marker, StringComparison.Ordinal) ? EventDocument.Of(content) : null;

    /// <summary>The name and the version the contract gives its API; none for what it does not say.</summary>
    internal (string? Name, string? Version) Info() =>
        (EventDocument.Words(document.Root["info"], "title"), EventDocument.Words(document.Root["info"], "version"));

    /// <summary>The message an example of this operation belongs to: the one of the longest name its own starts with.</summary>
    internal TranslatedMessage? MessageOf(string operation, string example) => messages
        .Where(message => message.Key.Operation.Value == operation && (message.Key.Name.Length == 0 || example.StartsWith(message.Key.Name + " ", StringComparison.Ordinal)))
        .MaxBy(message => message.Key.Name.Length);

    private void Add(EventOperation operation)
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        var key = new OperationKey(operation.Name);
        var carried = operation.Messages().ToList();
        foreach (var (written, place) in carried)
        {
            schemas.Spend();
            messages.Add(Message(new MessageKey(key, Unique(NameOf(written, place), names)), operation, written));
        }

        if (carried.Count == 0)
        {
            messages.Add(new TranslatedMessage(new MessageKey(key, string.Empty)) { Unsent = GapReason.ContentNotDescribed });
        }
    }

    /// <summary>The name the message gives itself, else the one of the reference to it, else its place; none when nothing names it.</summary>
    private string NameOf(JsonNode? written, string? place)
    {
        var name = document.WithTraits(written).Select(part => EventDocument.Words(part, "name")).FirstOrDefault(own => own is not null)
            ?? EventReferences.NameOf(written, place ?? string.Empty);
        return Cut(name).Trim();
    }

    /// <summary>The start of a long name, never cut inside a character a person reads as one.</summary>
    private static string Cut(string name)
    {
        var end = 0;
        while (end < name.Length && end + StringInfo.GetNextTextElementLength(name, end) is var next && next <= LongestName)
        {
            end = next;
        }

        return name[..end];
    }

    /// <summary>The name, told apart by its rank from the same one another message of the operation has.</summary>
    private static string Unique(string name, HashSet<string> taken)
    {
        var unique = name;
        for (var rank = 2; !taken.Add(unique); rank++)
        {
            unique = (name + " #" + rank).TrimStart();
        }

        return unique;
    }

    private TranslatedMessage Message(MessageKey key, EventOperation operation, JsonNode? written)
    {
        var parts = document.WithTraits(written);
        if (Unsent(operation, written, parts) is { } reason)
        {
            return new TranslatedMessage(key) { Unsent = reason };
        }

        var example = parts.SelectMany(part => EventDocument.Elements(EventDocument.Member(part, "examples"))).FirstOrDefault(declared => EventDocument.Member(declared, "payload") is not null);
        var content = MessageSchema.OfContent(parts.First(part => EventDocument.Member(part, "payload") is not null), document.References);
        return new TranslatedMessage(key)
        {
            Path = "/m" + messages.Count,
            Content = schemas.Of(content.Node!),
            Example = EventDocument.Member(example, "payload"),
            Headers = [.. HeadersOf(parts, EventDocument.Member(example, "headers"))],
        };
    }

    /// <summary>Why no example of the message is designed: what its channel asks for first, then what its content is.</summary>
    private GapReason? Unsent(EventOperation operation, JsonNode? written, IReadOnlyList<JsonNode> parts)
    {
        if (operation.Address?.Contains('{', StringComparison.Ordinal) is true)
        {
            return GapReason.ChannelParameters;
        }

        if (EventDocument.Member(operation.Operation, "reply") is not null)
        {
            return GapReason.ExpectsReply;
        }

        if (operation.Unresolved || document.References.IsUnresolved(written) || document.HasTraitElsewhere(written))
        {
            return GapReason.ContentElsewhere;
        }

        return ContentUnsent(parts);
    }

    private GapReason? ContentUnsent(IReadOnlyList<JsonNode> parts)
    {
        if (parts.FirstOrDefault(part => EventDocument.Member(part, "payload") is not null) is not { } declaring)
        {
            return GapReason.ContentNotDescribed;
        }

        if (document.References.IsUnresolved(EventDocument.Member(declaring, "payload")))
        {
            return GapReason.ContentElsewhere;
        }

        var content = MessageSchema.OfContent(declaring, document.References);
        if (content.Language is not SchemaLanguage.Json || !IsJson(parts))
        {
            return GapReason.ContentNotJson;
        }

        return content.SaysSomething(document.References) ? null : GapReason.ContentNotDescribed;
    }

    /// <summary>Whether the content is sent as JSON: the media type of the message, else that of the document; JSON when none is said.</summary>
    private bool IsJson(IReadOnlyList<JsonNode> parts) =>
        (parts.Select(part => EventDocument.Words(part, "contentType")).FirstOrDefault(said => said is not null) ?? EventDocument.Words(document.Root, "defaultContentType"))
            ?.Contains("json", StringComparison.OrdinalIgnoreCase) ?? true;

    /// <summary>The headers the message and its traits declare, the first of a name kept, with the value the example of the contract gives each.</summary>
    private IEnumerable<TranslatedHeader> HeadersOf(IReadOnlyList<JsonNode> parts, JsonNode? example)
    {
        var walk = new OrderedDictionary<JsonNode, bool>(ReferenceEqualityComparer.Instance);
        foreach (var declared in parts.Select(part => MessageSchema.OfHeaders(part, document.References).Node))
        {
            Collect(declared, walk);
        }

        var required = walk.Keys.SelectMany(part => EventDocument.Elements(EventDocument.Member(part, "required"))).OfType<JsonValue>()
            .Where(name => name.GetValueKind() is JsonValueKind.String).Select(name => name.GetValue<string>()).ToHashSet(StringComparer.Ordinal);
        return walk.Keys.SelectMany(part => EventDocument.Members(EventDocument.Member(part, "properties")))
            .DistinctBy(header => header.Key, StringComparer.OrdinalIgnoreCase)
            .Select(header => new TranslatedHeader(header.Key, schemas.Of(header.Value ?? new JsonObject()), required.Contains(header.Key), EventDocument.Member(example, header.Key)));
    }

    /// <summary>A schema of headers, then those it is made of (<c>allOf</c>), each once.</summary>
    private void Collect(JsonNode? schema, OrderedDictionary<JsonNode, bool> walk)
    {
        if (document.References.Target(schema) is not { } part || !walk.TryAdd(part, true))
        {
            return;
        }

        schemas.Spend();
        foreach (var member in EventDocument.Elements(EventDocument.Member(part, "allOf")))
        {
            Collect(member, walk);
        }
    }

    private string Written(JsonObject components)
    {
        for (var index = 0; index < messages.Count; index++)
        {
            messages[index] = messages[index].Untold is { } reason ? new TranslatedMessage(messages[index].Key) { Unsent = reason } : messages[index];
        }

        var requests = new JsonObject
        {
            ["openapi"] = "3.1.0",
            ["info"] = new JsonObject { ["title"] = Info().Name, ["version"] = Info().Version },
            ["paths"] = new JsonObject(messages.Where(message => message.Path is not null)
                .Select(message => KeyValuePair.Create(message.Path!, (JsonNode?)new JsonObject { ["post"] = message.AsRequest() }))),
            ["components"] = new JsonObject { ["schemas"] = components },
        };
        // As YAML, not as JSON: the escaped pairs JSON writes a character such as an emoji with are no YAML.
        return JsonAsYaml.Parsed(requests.ToJsonString()) is YamlMappingNode written ? ContractGuard.Written(written) : throw new EventSchemas.TooManyPartsException();
    }
}

/// <summary>A header of a message: its schema, whether each message holds it, and the value the contract's own example gives it.</summary>
internal sealed record TranslatedHeader(string Name, EventSchema Schema, bool Required, JsonNode? Example);

/// <summary>A message of the contract: a request of the translated document, or the reason it is none.</summary>
internal sealed record TranslatedMessage(MessageKey Key)
{
    internal string? Path { get; init; }

    internal EventSchema? Content { get; init; }

    internal JsonNode? Example { get; init; }

    internal IReadOnlyList<TranslatedHeader> Headers { get; init; } = [];

    /// <summary>Why no example of it is designed.</summary>
    internal GapReason? Unsent { get; init; }

    /// <summary>The operation of the translated document that stands for it; none when it has no example.</summary>
    internal string? Request => Path is null ? null : "POST " + Path;

    /// <summary>Why one of its schemas is not told, once all are written.</summary>
    internal GapReason? Untold => Content?.Untold ?? Headers.Select(header => header.Schema.Untold).FirstOrDefault(untold => untold is not null);

    internal JsonObject AsRequest()
    {
        var media = new JsonObject { ["schema"] = EventSchemas.Reference(Content!) };
        if (Example is { } example)
        {
            media["example"] = example.DeepClone();
        }

        return new JsonObject
        {
            ["parameters"] = new JsonArray([.. Headers.Select(Parameter)]),
            ["requestBody"] = new JsonObject { ["required"] = true, ["content"] = new JsonObject { ["application/json"] = media } },
            // A document without response is no valid OpenAPI one; the design never reads it: nothing answers a message.
            ["responses"] = new JsonObject { ["202"] = new JsonObject { ["description"] = "Sent" } },
        };
    }

    private static JsonNode Parameter(TranslatedHeader header)
    {
        var parameter = new JsonObject { ["name"] = header.Name, ["in"] = "header", ["required"] = header.Required, ["schema"] = EventSchemas.Reference(header.Schema) };
        if (header.Example is { } example)
        {
            parameter["example"] = example.DeepClone();
        }

        return parameter;
    }
}
