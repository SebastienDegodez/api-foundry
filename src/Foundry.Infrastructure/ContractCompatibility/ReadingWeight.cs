using Foundry.Application.ContractAudits.Published;
using Foundry.Infrastructure.AsyncApi;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Nodes;

namespace Foundry.Infrastructure.ContractCompatibility;

/// <summary>What the channels of one contract may weigh: a part many channels share is told by each of them, so that a short text could give an endless description.</summary>
internal sealed class ReadingWeight
{
    /// <summary>The characters of the texts kept beside the fields, each part counted for a few.</summary>
    private const long Most = 5_000_000;

    /// <summary>What a part weighs beside its texts: its name, its place in the page.</summary>
    private const long OfAPart = 50;

    private long taken;

    /// <summary>Counts these parts; beyond the bound, the contract is refused as too large.</summary>
    internal void Parts(long count) => Take(count * OfAPart);

    /// <summary>The first of these members a part writes, trimmed, as written; none when it writes none of them.</summary>
    internal string? Text(IReadOnlyList<JsonNode> parts, params string[] names)
    {
        var text = names.SelectMany(name => parts.Select(part => EventDocument.Words(part, name))).FirstOrDefault(written => written is not null)?.Trim();
        return Kept(text);
    }

    /// <summary>This text, counted.</summary>
    [return: NotNullIfNotNull(nameof(text))]
    internal string? Kept(string? text)
    {
        Take(text?.Length ?? 0);
        return text;
    }

    private void Take(long weight)
    {
        taken += weight;
        if (taken > Most)
        {
            throw new ContractNotReadableException(ContractNotReadableReason.TooLarge);
        }
    }
}
