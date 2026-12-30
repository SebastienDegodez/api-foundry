using System.Globalization;
using System.Text.Json.Nodes;
using Foundry.Infrastructure.Checks;
using Foundry.Infrastructure.OpenApi;

namespace Foundry.Infrastructure.AsyncApi;

/// <summary>An AsyncAPI document as a tree, and the references it holds. A part that is not written as the specification says reads as an absent one.</summary>
internal sealed class EventDocument
{
    private readonly ToldOnce<JsonNode, IReadOnlyList<JsonNode>> parts;
    private readonly ToldOnce<JsonNode, bool> elsewhere;

    private EventDocument(JsonObject root)
    {
        Root = root;
        References = new EventReferences(root);
        parts = new ToldOnce<JsonNode, IReadOnlyList<JsonNode>>(own => [own, .. Elements(Member(own, "traits")).Select(References.Target).OfType<JsonNode>().Distinct(ReferenceEqualityComparer.Instance).OfType<JsonNode>()]);
        elsewhere = new ToldOnce<JsonNode, bool>(own => Elements(Member(own, "traits")).Any(References.IsUnresolved));
    }

    internal JsonObject Root { get; }

    internal EventReferences References { get; }

    /// <summary>Whether it follows the third version, which tells the operations from the channels.</summary>
    internal bool IsThird => Words(Root, "asyncapi")!.StartsWith("3.", StringComparison.Ordinal);

    /// <summary>The document of this text; none when it is no AsyncAPI 2.x or 3.x document.</summary>
    internal static EventDocument? Of(string content) =>
        ContractGuard.GuardedEvents(content) is { } guarded && YamlDocument.Read(guarded).Tree is JsonObject root ? new EventDocument(root) : null;

    /// <summary>The members of a map of the document, each by its name.</summary>
    internal static IEnumerable<KeyValuePair<string, JsonNode?>> Members(JsonNode? map) => map as JsonObject ?? [];

    /// <summary>The elements of a list of the document.</summary>
    internal static IEnumerable<JsonNode?> Elements(JsonNode? list) => list as JsonArray ?? [];

    /// <summary>The member of a node; none for a node that has no member.</summary>
    internal static JsonNode? Member(JsonNode? node, string name) => (node as JsonObject)?[name];

    /// <summary>The text a node writes under this name; none when it is absent, blank or no text.</summary>
    internal static string? Words(JsonNode? node, string name) => Member(node, name) switch
    {
        JsonValue value when value.TryGetValue<string>(out var text) => string.IsNullOrWhiteSpace(text) ? null : text,
        JsonValue value when value.TryGetValue<decimal>(out var number) => number.ToString(CultureInfo.InvariantCulture),
        _ => null,
    };

    /// <summary>What the messages of an operation of the second version are: the one it writes, or each of those it may be, there or in the shared message it refers to.</summary>
    internal IReadOnlyList<JsonNode?> MessagesOf(JsonNode? operation) => Member(operation, "message") switch
    {
        null => [],
        var message when Member(References.Target(message), "oneOf") is JsonArray several => [.. several],
        var message => [message],
    };

    /// <summary>The shared parts of this kind (<c>messages</c>, <c>schemas</c>).</summary>
    internal IEnumerable<KeyValuePair<string, JsonNode?>> Components(string kind) => Members(Member(Root["components"], kind));

    /// <summary>A part, then the traits it takes, which complete it: each where it is declared.</summary>
    internal IReadOnlyList<JsonNode> WithTraits(JsonNode? part) =>
        References.Target(part) is { } own ? parts.Of(own) : [];

    /// <summary>Whether a part takes a trait of another document, or one this document does not hold: what it adds is not known.</summary>
    internal bool HasTraitElsewhere(JsonNode? part) => References.Target(part) is { } own && elsewhere.Of(own);
}
