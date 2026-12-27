using System.Text.Json.Nodes;
using Foundry.Infrastructure.Checks;

namespace Foundry.Infrastructure.ContractScores.Contract;

/// <summary>
/// Whether the examples of a message follow the schema of its content: its own, else those of the schema. They are judged when
/// the schema is a JSON Schema, and taken as given in another language. A schema is built once, whoever refers to it, and what
/// is built and read is bounded, in characters, as what is evaluated is (<see cref="JudgementBudget"/>): an example beyond proves nothing.
/// </summary>
internal sealed class MessageExamples(EventDocument document, CancellationToken cancellationToken)
{
    /// <summary>The characters of the schemas and of the examples judged for one contract: ten times those of the longest one.</summary>
    private const long Characters = 10L * OpenApi.ReadingLimits.Characters;

    private readonly JudgementBudget budget = new();
    private readonly ToldOnce<JsonNode, ContractSchema> schemas = new(schema => ContractSchema.Of(document.Root, schema));
    private readonly ToldOnce<JsonNode, long> lengths = new(part => part.ToJsonString().Length);
    private readonly Dictionary<(JsonNode Schema, JsonNode Examples), bool> judged = [];
    private long left = Characters;

    /// <summary>Whether a message, told by these parts, gives examples of its content that this content accepts.</summary>
    internal bool AreIn(IReadOnlyList<JsonNode> parts)
    {
        var content = parts.Select(part => MessageSchema.OfContent(part, document.References)).FirstOrDefault(schema => schema.SaysSomething(document.References));
        if (document.References.Target(content?.Node) is not { } schema)
        {
            return false;
        }

        // The message first, then each trait: the examples of the first one that gives some are its examples.
        var own = parts.Select(part => EventDocument.Member(part, "examples")).FirstOrDefault(given => Payloads(given).Any());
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
        return left > 0 && DeclaredExamples.Conform(values, () => Built(schema), budget, cancellationToken) && left > 0;
    }

    private ContractSchema Built(JsonNode schema)
    {
        var built = schemas.Of(schema);
        left -= built.Length;
        return built;
    }
}
