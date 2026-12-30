using System.Text.Json.Nodes;
using Foundry.Infrastructure.Checks;
using Foundry.Infrastructure.OpenApi;

namespace Foundry.Infrastructure.AsyncApi;

/// <summary>The references of an AsyncAPI document, followed inside it only.</summary>
internal sealed class EventReferences
{
    /// <summary>The links of a chain of references followed: the guard refuses a longer one.</summary>
    internal const int LongestChain = 10;

    /// <summary>The members whose keys are names the author chose, which may be those of a keyword (<c>default</c>, <c>$ref</c>).</summary>
    private static readonly HashSet<string> MapsOfNames = new(StringComparer.Ordinal)
    {
        "channels", "operations", "messages", "servers", "variables", "parameters", "properties", "patternProperties", "dependentSchemas", "definitions", "$defs",
    };

    private readonly JsonObject root;
    private readonly List<string> written;
    private readonly ToldOnce<JsonNode, JsonNode?> next;

    internal EventReferences(JsonObject root)
    {
        this.root = root;
        written = [.. Written(root, names: false)];
        next = new ToldOnce<JsonNode, JsonNode?>(node => At(Of(node)!));
    }

    /// <summary>The first reference to another document; none when the contract holds in one.</summary>
    internal string? Leaving() => written.Find(reference => !reference.StartsWith('#'));

    /// <summary>Whether a reference leads to nothing the contract declares.</summary>
    internal bool HasBroken() => written.Exists(reference => At(reference) is null);

    /// <summary>What this node is once its references are followed; none for a reference to nothing.</summary>
    internal JsonNode? Target(JsonNode? node)
    {
        for (var links = 0; links < LongestChain && Of(node) is not null; links++)
        {
            node = next.Of(node!);
        }

        return Of(node) is null ? node : null;
    }

    /// <summary>Whether this node refers to another document, or to nothing this one declares.</summary>
    internal bool IsUnresolved(JsonNode? node) => Of(node) is not null && Target(node) is null;

    /// <summary>The reference a node is; none for any other node.</summary>
    internal static string? Of(JsonNode? node) => EventDocument.Words(node, "$ref");

    /// <summary>The name of the part a node refers to (<c>#/components/messages/ClaimDeclared</c>), else this one.</summary>
    internal static string NameOf(JsonNode? node, string otherwise) => Of(node) is ['#', ..] reference && ValuePlace.Steps(Uri.UnescapeDataString(reference[1..])) is [.., var last] ? last : otherwise;

    /// <summary>The part of the document this reference names; none when it names nothing of it, or leads to another document.</summary>
    internal JsonNode? At(string reference) => !reference.StartsWith('#') ? null : reference == "#" ? root : ValuePlace.Steps(Uri.UnescapeDataString(reference[1..])).Aggregate((JsonNode?)root, ContractSchema.Step);

    /// <summary>Every reference the document writes, the data of the examples aside and the names the author chose.</summary>
    private static IEnumerable<string> Written(JsonNode? node, bool names) => node switch
    {
        JsonArray list => list.SelectMany(element => Written(element, names: false)),
        JsonObject map => map.SelectMany(member => names && !IsReference(member.Key, member.Value) ? Written(member.Value, names: false) : Keyword(member.Key, member.Value)),
        _ => [],
    };

    /// <summary>Whether a member refers to another part, a whole map of names too: a part named <c>$ref</c> would be no text.</summary>
    private static bool IsReference(string name, JsonNode? value) => name is "$ref" && value is JsonValue one && one.TryGetValue<string>(out _);

    private static IEnumerable<string> Keyword(string name, JsonNode? value) => name switch
    {
        _ when IsReference(name, value) => [value!.GetValue<string>()],
        "examples" => [],
        _ when ContractGuard.ExampleData.Contains(name) => [],
        "components" => EventDocument.Members(value).SelectMany(kind => IsReference(kind.Key, kind.Value) ? Keyword(kind.Key, kind.Value) : Written(kind.Value, names: true)),
        _ => Written(value, MapsOfNames.Contains(name)),
    };
}
