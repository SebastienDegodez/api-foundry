using System.Text.Json.Nodes;
using Foundry.Infrastructure.Checks;
using Foundry.Infrastructure.OpenApi;
using Json.Schema;
using Foundry.Infrastructure.AsyncApi;

namespace Foundry.Infrastructure.ContractScores.Contract;

/// <summary>
/// Whether the examples of each message follow the schema of its content: its own, else those of the schema. They are judged when
/// the schema is a JSON Schema, and taken as given in another language. The messages of one schema are judged together, so that a
/// schema is built once and one is held at a time. What is built and read is bounded, in characters, as what is evaluated is
/// (<see cref="JudgementBudget"/>): an example beyond proves nothing.
/// </summary>
internal sealed class MessageExamples
{
    /// <summary>
    /// The characters of the schemas built and of the examples judged for one contract: six times those of the longest one, since
    /// each schema is built with all it refers to and the messages of an honest contract share their models.
    /// More would let a hostile one hold a pass for tens of seconds.
    /// </summary>
    private const long Characters = 6L * ReadingLimits.Characters;

    private readonly EventDocument document;
    private readonly CancellationToken cancellationToken;
    private readonly JudgementBudget budget = new();
    private readonly ToldOnce<JsonNode, IReadOnlyList<JsonNode>> payloads = new(examples =>
        [.. EventDocument.Elements(examples).Select(example => EventDocument.Member(example, "payload")).OfType<JsonNode>()]);
    private readonly ToldOnce<JsonNode, long> lengths = new(part => part.ToJsonString().Length);
    private long left = Characters;

    internal MessageExamples(EventDocument document, CancellationToken cancellationToken)
    {
        this.document = document;
        this.cancellationToken = cancellationToken;
    }

    /// <summary>For each message, told by its parts, whether it gives examples of its content that this content accepts.</summary>
    internal IReadOnlyList<bool> AreIn(IEnumerable<IReadOnlyList<JsonNode>> messages)
    {
        List<ShownContent?> contents = [.. messages.Select(Content)];
        var followed = contents.OfType<ShownContent>().Distinct().GroupBy(content => content.Schema).SelectMany(Followed).ToHashSet();
        return [.. contents.Select(content => content is not null && followed.Contains(content))];
    }

    /// <summary>The content of a message with its examples; none for a message without content or without example.</summary>
    private ShownContent? Content(IReadOnlyList<JsonNode> parts)
    {
        var content = parts.Select(part => MessageSchema.OfContent(part, document.References)).FirstOrDefault(schema => schema.SaysSomething(document.References));
        if (document.References.Target(content?.Node) is not { } schema)
        {
            return null;
        }

        // The message first, then each trait: the examples of the first one that gives some are its examples.
        var own = parts.Select(part => EventDocument.Member(part, "examples")).OfType<JsonNode>().FirstOrDefault(examples => payloads.Of(examples).Count > 0);
        return (own ?? EventDocument.Member(schema, "examples")) is { } examples ? new ShownContent(schema, content!.Language, examples) { OfSchema = own is null } : null;
    }

    /// <summary>Those of the contents of one schema whose examples follow it.</summary>
    private IEnumerable<ShownContent> Followed(IGrouping<JsonNode, ShownContent> contents)
    {
        // Built once, and refused once when it cannot be.
        var built = new Lazy<ContractSchema>(() => ContractSchema.Of(document.Root, contents.Key, Charge));
        return contents.Where(content => Values(content) is { Count: > 0 } values
            && (content.Language is not SchemaLanguage.Json || Conform(content.Examples, values, built)));
    }

    private IReadOnlyList<JsonNode> Values(ShownContent content) =>
        content.OfSchema ? [.. EventDocument.Elements(content.Examples).OfType<JsonNode>()] : payloads.Of(content.Examples);

    private bool Conform(JsonNode examples, IReadOnlyList<JsonNode> values, Lazy<ContractSchema> built)
    {
        left -= lengths.Of(examples);
        return left > 0 && DeclaredExamples.Conform(values, () => built.Value, budget, cancellationToken);
    }

    /// <summary>What a schema costs, charged before it is built: one that cannot be built costs as much.</summary>
    private void Charge(long characters)
    {
        left -= characters;
        if (left <= 0)
        {
            throw new JsonSchemaException("The schemas of the messages are too long to be judged together.");
        }
    }

    /// <summary>A schema and the examples that show it, those of a message or its own: each is the node of the document that declares it.</summary>
    private sealed record ShownContent(JsonNode Schema, SchemaLanguage Language, JsonNode Examples)
    {
        internal bool OfSchema { get; init; }
    }
}
