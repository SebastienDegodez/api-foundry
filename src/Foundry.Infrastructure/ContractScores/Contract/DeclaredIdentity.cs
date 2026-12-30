using System.Text.Json.Nodes;
using Foundry.Infrastructure.AsyncApi;

namespace Foundry.Infrastructure.ContractScores.Contract;

/// <summary>
/// What tells one message from another, a duplicate carrying the same: an identifier in its headers, or a content that is itself an
/// event of the CloudEvents standard, unique by its source and its identifier.
/// </summary>
internal sealed class DeclaredIdentity(EventReferences references)
{
    /// <summary>The names, without case nor separator, of a header that identifies a message.</summary>
    private static readonly HashSet<string> Identifiers = new(StringComparer.Ordinal)
    {
        "id", "ceid", "cloudeventsid", "eventid", "messageid", "xeventid", "xmessageid", "idempotencykey", "xidempotencykey", "deduplicationid", "messagededuplicationid",
    };

    private readonly Dictionary<JsonNode, Identity> known = new(ReferenceEqualityComparer.Instance);

    /// <summary>What the fields of a schema give, those of the schemas it is made of included.</summary>
    [Flags]
    private enum Identity
    {
        None = 0,
        Header = 1,
        Id = 2,
        Source = 4,
        Version = 8,
        CloudEvent = Id | Source | Version,
    }

    internal bool IsIn(JsonNode message) =>
        Of(MessageSchema.OfHeaders(message, references)).HasFlag(Identity.Header) || Of(MessageSchema.OfContent(message, references)).HasFlag(Identity.CloudEvent);

    /// <summary>
    /// Each schema is read once, whoever refers to it: the schemas this one is made of are found first, itself among them or not,
    /// then each gives what it has to those it is part of, once however many times they name it, and again when it learns more.
    /// </summary>
    private Identity Of(MessageSchema schema)
    {
        if (references.Target(schema.Node) is not JsonObject target)
        {
            return Identity.None;
        }

        var wholes = new Dictionary<JsonNode, List<JsonNode>>(ReferenceEqualityComparer.Instance);
        var found = new Queue<JsonObject>([target]);
        var told = new Queue<JsonNode>();
        while (found.TryDequeue(out var whole))
        {
            if (!known.TryAdd(whole, EventDocument.Members(whole["properties"]).Aggregate(Identity.None, (own, field) => own | Named(field.Key))))
            {
                continue;
            }

            foreach (var part in EventDocument.Elements(whole["allOf"]).Select(references.Target).OfType<JsonObject>())
            {
                if (!wholes.TryGetValue(part, out var others))
                {
                    others = wholes[part] = [];
                    told.Enqueue(part);
                }

                others.Add(whole);
                found.Enqueue(part);
            }
        }

        while (told.TryDequeue(out var part))
        {
            foreach (var whole in wholes.GetValueOrDefault(part, []).Where(whole => (known[whole] | known[part]) != known[whole]))
            {
                known[whole] |= known[part];
                told.Enqueue(whole);
            }
        }

        return known[target];
    }

    private static Identity Named(string field) =>
        (Identifiers.Contains(string.Concat(field.Where(char.IsLetterOrDigit)).ToLowerInvariant()) ? Identity.Header : Identity.None) | field switch
        {
            "id" => Identity.Id,
            "source" => Identity.Source,
            "specversion" => Identity.Version,
            _ => Identity.None,
        };
}
