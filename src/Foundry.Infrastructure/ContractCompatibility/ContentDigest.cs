using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Foundry.Application.ContractAudits.Published;
using Foundry.Infrastructure.AsyncApi;

namespace Foundry.Infrastructure.ContractCompatibility;

/// <summary>
/// The digest of a content in a language Foundry does not compare, each reference it makes to another part of the contract replaced by
/// what is there: two contracts that say the same give the same digest, wherever they write it. A part is digested once however many refer
/// to it, and counted by <paramref name="step"/>; one that holds itself is told by how far above it is.
/// </summary>
internal sealed class ContentDigest(EventReferences references, Action<int> step)
{
    private const int DepthLimit = 256;

    private readonly Dictionary<JsonNode, string?> known = new(ReferenceEqualityComparer.Instance);
    private readonly List<JsonNode> following = [];

    /// <summary>The digest of this content; none when a part of it is in another file, which may change alone, or nowhere.</summary>
    internal string? Of(JsonNode? written)
    {
        if (references.IsUnresolved(written))
        {
            return null;
        }

        if (references.Target(written) is not { } node)
        {
            return "null";
        }

        if (following.LastIndexOf(node) is >= 0 and var place)
        {
            return "^" + (following.Count - place);
        }

        if (!known.TryGetValue(node, out var digest))
        {
            digest = Followed(node);
            known[node] = digest;
        }

        return digest;
    }

    private string? Followed(JsonNode node)
    {
        step(1);
        if (following.Count >= DepthLimit)
        {
            throw new ContractNotReadableException(ContractNotReadableReason.TooLarge);
        }

        following.Add(node);
        var said = node switch
        {
            JsonObject members => Whole("{", members.Select(member => (JsonValue.Create(member.Key).ToJsonString(), member.Value))),
            JsonArray items => Whole("[", items.Select(item => (string.Empty, item))),
            _ => node.ToJsonString(),
        };
        following.RemoveAt(following.Count - 1);
        return said is null ? null : Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(said)));
    }

    /// <summary>The digests of the parts, each after its name; none when one has none.</summary>
    private string? Whole(string kind, IEnumerable<(string Name, JsonNode? Part)> parts)
    {
        var said = new StringBuilder(kind);
        foreach (var (name, part) in parts)
        {
            if (Of(part) is not { } digest)
            {
                return null;
            }

            said.Append(name).Append(':').Append(digest).Append(',');
        }

        return said.ToString();
    }
}
