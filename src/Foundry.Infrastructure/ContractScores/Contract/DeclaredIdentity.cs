using System.Text.Json.Nodes;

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
        Of(EventDocument.Member(message, "headers"), 0).HasFlag(Identity.Header)
        || Of(MessageSchema.OfContent(message, references).Node, 0).HasFlag(Identity.CloudEvent);

    /// <summary>
    /// Each schema is read once, whoever refers to it: one that contains itself adds nothing to itself, and one deeper than any
    /// real contract goes gives nothing.
    /// </summary>
    private Identity Of(JsonNode? schema, int depth)
    {
        if (depth == DeclaredEventFields.Depth || references.Target(schema) is not JsonObject target)
        {
            return Identity.None;
        }

        if (known.TryGetValue(target, out var read))
        {
            return read;
        }

        known[target] = Identity.None;
        var own = EventDocument.Members(target["properties"]).Aggregate(Identity.None, (found, field) => found | Named(field.Key));
        return known[target] = EventDocument.Elements(target["allOf"]).Aggregate(own, (found, part) => found | Of(part, depth + 1));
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
