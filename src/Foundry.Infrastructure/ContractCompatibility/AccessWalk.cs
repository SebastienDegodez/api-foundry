using System.Text.Json.Nodes;
using Foundry.Application.ContractAudits.Published;
using Foundry.Infrastructure.AsyncApi;

namespace Foundry.Infrastructure.ContractCompatibility;

/// <summary>The accesses the <c>security</c> of an AsyncAPI document asks for, in the words of those of an OpenAPI contract.</summary>
internal sealed class AccessWalk(EventDocument document, ReadingWeight weight)
{
    /// <summary>The most accesses kept: a server declares one or two.</summary>
    private const int Most = 20;

    /// <summary>What the first of these parts that says it asks for; none when none does. An empty list says that nothing is asked.</summary>
    internal DescribedAccess? Of(IReadOnlyList<JsonNode> parts)
    {
        if (parts.Select(part => EventDocument.Member(part, "security")).OfType<JsonArray>().FirstOrDefault() is not { } declared)
        {
            return null;
        }

        List<JsonNode?> ways = [.. declared.Take(Most)];
        return new DescribedAccess([.. ways.Select(Way).Where(way => way.Length > 0).Distinct()], ways.Any(way => way is JsonObject { Count: 0 }));
    }

    /// <summary>One way in: the third version writes or refers to a scheme, the second names those asked for together.</summary>
    private string Way(JsonNode? way) => document.IsThird
        ? way is JsonObject { Count: 0 } ? string.Empty : Scheme(document.References.Target(way), EventReferences.NameOf(way, string.Empty))
        : string.Join(" + ", EventDocument.Members(way).Take(Most).Select(named => Scheme(Shared(named.Key), named.Key)));

    private JsonNode? Shared(string name) =>
        document.References.Target(EventDocument.Member(EventDocument.Member(document.Root["components"], "securitySchemes"), name));

    /// <summary>A security scheme by its type and what tells it apart; the key of an HTTP header is written as OpenAPI writes it.</summary>
    private string Scheme(JsonNode? scheme, string name) => weight.Kept(EventDocument.Words(scheme, "type") switch
    {
        null => "undefined " + name,
        "http" => "http " + EventDocument.Words(scheme, "scheme"),
        "httpApiKey" => "apiKey " + EventDocument.Words(scheme, "in") + " " + EventDocument.Words(scheme, "name"),
        "apiKey" => "apiKey " + EventDocument.Words(scheme, "in"),
        { } type => type,
    });
}
