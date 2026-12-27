using System.Text.Json.Nodes;
using Foundry.Domain.ContractScores.Contract;
using Foundry.Infrastructure.Checks;

namespace Foundry.Infrastructure.ContractScores.Contract;

/// <summary>
/// The messages of an AsyncAPI document, each with what the contract says of it, itself or by its traits. An example is judged
/// by its schema when this one is a JSON Schema, within the <see cref="JudgementBudget"/> of the contract; one of another
/// language is taken as given.
/// </summary>
internal static class DeclaredMessages
{
    /// <summary>The names, without case nor separator, of a header that tells one message from another: a duplicate carries the same.</summary>
    private static readonly HashSet<string> Identifiers = new(StringComparer.Ordinal)
    {
        "id", "ceid", "cloudeventsid", "eventid", "messageid", "xeventid", "xmessageid", "idempotencykey", "xidempotencykey", "deduplicationid", "messagededuplicationid",
    };

    /// <summary>What a content holds when it is itself an event of the CloudEvents standard: its source and its identifier make it unique.</summary>
    private static readonly string[] CloudEvent = ["specversion", "source", "id"];

    internal static IReadOnlyList<EventMessage> Of(EventDocument document, DeclaredRoutes routes, CancellationToken cancellationToken)
    {
        var budget = new JudgementBudget();
        return [.. routes.Messages.Select(message => new EventMessage(message.Place, Traits(document, document.WithTraits(message.Node), budget, cancellationToken).ToHashSet()))];
    }

    private static IEnumerable<MessageTrait> Traits(EventDocument document, IReadOnlyList<JsonNode> parts, JudgementBudget budget, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        (MessageTrait Trait, Func<bool> Told)[] traits =
        [
            (MessageTrait.Explained, () => Says(parts, "name", "title") && Says(parts, "summary", "description")),
            (MessageTrait.Content, () => parts.Any(part => MessageSchema.OfContent(part).SaysSomething(document.References))),
            (MessageTrait.Example, () => IsExemplified(document, parts, budget, cancellationToken)),
            (MessageTrait.Format, () => Says([.. parts, document.Root], "contentType", "defaultContentType")),
            (MessageTrait.Correlation, () => parts.Any(part => EventDocument.Words(document.References.Target(EventDocument.Member(part, "correlationId")), "location") is not null)),
            (MessageTrait.Identifier, () => IsIdentified(document, parts)),
        ];
        return traits.Where(trait => trait.Told()).Select(trait => trait.Trait);
    }

    /// <summary>Whether one of these parts writes one of these texts.</summary>
    private static bool Says(IEnumerable<JsonNode> parts, params string[] names) => parts.Any(part => names.Any(name => EventDocument.Words(part, name) is not null));

    /// <summary>Whether its headers have an identifier, or its content is an event of the CloudEvents standard.</summary>
    private static bool IsIdentified(EventDocument document, IReadOnlyList<JsonNode> parts) =>
        parts.SelectMany(part => FieldsOf(document, EventDocument.Member(part, "headers"), 0)).Any(name => Identifiers.Contains(Bare(name)))
        || parts.Any(part => !CloudEvent.Except(FieldsOf(document, MessageSchema.OfContent(part).Node, 0)).Any());

    /// <summary>The names of the fields of a schema, those of the schemas it is made of included.</summary>
    private static IEnumerable<string> FieldsOf(EventDocument document, JsonNode? schema, int depth)
    {
        var target = depth < DeclaredEventFields.Depth ? document.References.Target(schema) : null;
        return EventDocument.Members(EventDocument.Member(target, "properties")).Select(field => field.Key)
            .Concat(EventDocument.Elements(EventDocument.Member(target, "allOf")).SelectMany(part => FieldsOf(document, part, depth + 1)));
    }

    private static string Bare(string name) => string.Concat(name.Where(char.IsLetterOrDigit)).ToLowerInvariant();

    /// <summary>Whether it gives examples of its content, all accepted by its schema: its own, else those of the schema.</summary>
    private static bool IsExemplified(EventDocument document, IReadOnlyList<JsonNode> parts, JudgementBudget budget, CancellationToken cancellationToken)
    {
        var schema = parts.Select(MessageSchema.OfContent).FirstOrDefault(schema => schema.SaysSomething(document.References));
        if (schema is null)
        {
            return false;
        }

        var examples = Examples(document, parts, schema);
        ContractSchema? built = null;
        return examples.Count > 0
            && (schema.Language is not SchemaLanguage.Json || DeclaredExamples.Conform(examples, () => built ??= ContractSchema.Of(document.Root, schema.Node!), budget, cancellationToken));
    }

    private static List<JsonNode> Examples(EventDocument document, IReadOnlyList<JsonNode> parts, MessageSchema schema)
    {
        var own = parts.SelectMany(part => EventDocument.Elements(EventDocument.Member(part, "examples"))).Select(example => EventDocument.Member(example, "payload")).OfType<JsonNode>().ToList();
        return own.Count > 0 ? own : [.. EventDocument.Elements(EventDocument.Member(document.References.Target(schema.Node), "examples")).OfType<JsonNode>()];
    }
}
