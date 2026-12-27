using System.Text.Json.Nodes;
using Foundry.Infrastructure.Checks;
using Foundry.Infrastructure.OpenApi;
using Json.Schema;

namespace Foundry.Infrastructure.ContractScores.Contract;

/// <summary>
/// Whether the examples of a message follow the schema of its content: its own, else those of the schema. They are judged when
/// the schema is a JSON Schema, and taken as given in another language. One schema is held at a time, as for the calls, and what
/// is built and read is bounded, in characters, as what is evaluated is (<see cref="JudgementBudget"/>): an example beyond proves nothing.
/// </summary>
internal sealed class MessageExamples
{
    /// <summary>The characters of the schemas built and of the examples judged for one contract: some times those of the longest one.</summary>
    private const long Characters = 3L * ReadingLimits.Characters;

    private readonly EventDocument document;
    private readonly CancellationToken cancellationToken;
    private readonly JudgementBudget budget = new();
    private readonly ToldOnce<JsonNode, bool> shown = new(examples => Payloads(examples).Any());
    private readonly ToldOnce<JsonNode, long> lengths = new(part => part.ToJsonString().Length);
    private readonly Dictionary<(JsonNode Schema, JsonNode Examples), bool> judged = [];
    private (JsonNode Schema, ContractSchema Built)? held;
    private long left = Characters;

    internal MessageExamples(EventDocument document, CancellationToken cancellationToken)
    {
        this.document = document;
        this.cancellationToken = cancellationToken;
    }

    /// <summary>Whether a message, told by these parts, gives examples of its content that this content accepts.</summary>
    internal bool AreIn(IReadOnlyList<JsonNode> parts)
    {
        var content = parts.Select(part => MessageSchema.OfContent(part, document.References)).FirstOrDefault(schema => schema.SaysSomething(document.References));
        if (document.References.Target(content?.Node) is not { } schema)
        {
            return false;
        }

        // The message first, then each trait: the examples of the first one that gives some are its examples.
        var own = parts.Select(part => EventDocument.Member(part, "examples")).OfType<JsonNode>().FirstOrDefault(shown.Of);
        var examples = own ?? EventDocument.Member(schema, "examples");
        return examples is not null && Follow(schema, examples, content!.Language, own is null);
    }

    private static IEnumerable<JsonNode> Payloads(JsonNode? examples) =>
        EventDocument.Elements(examples).Select(example => EventDocument.Member(example, "payload")).OfType<JsonNode>();

    private bool Follow(JsonNode schema, JsonNode examples, SchemaLanguage language, bool ofSchema)
    {
        if (judged.TryGetValue((schema, examples), out var known))
        {
            return known;
        }

        List<JsonNode> values = [.. ofSchema ? EventDocument.Elements(examples).OfType<JsonNode>() : Payloads(examples)];
        return judged[(schema, examples)] = values.Count > 0 && (language is not SchemaLanguage.Json || Conform(schema, examples, values));
    }

    private bool Conform(JsonNode schema, JsonNode examples, List<JsonNode> values)
    {
        left -= lengths.Of(examples);
        return left > 0 && DeclaredExamples.Conform(values, () => Built(schema), budget, cancellationToken);
    }

    private ContractSchema Built(JsonNode schema)
    {
        if (held is not { } last || !ReferenceEquals(last.Schema, schema))
        {
            held = null;
            last = (schema, ContractSchema.Of(document.Root, schema, Charge));
            held = last;
        }

        return last.Built;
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
}
