using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Infrastructure.AsyncApi;

namespace Foundry.Infrastructure.ContractCompatibility;

/// <summary>
/// Reads the channels of an AsyncAPI 2.x or 3.x contract (anti-corruption layer), in the document the score of the contract reads too
/// (<see cref="EventDocument"/>), within the same limits, and the fields of its messages as those of an OpenAPI contract
/// (<see cref="SchemaFields"/>). No other document is opened.
/// </summary>
internal sealed class YamlChannelDescriptions : IChannelDescriptions
{
    /// <summary>The most fields a description holds, whatever the length of its text.</summary>
    private const long FieldLimit = 100_000;

    private const int FieldAllowance = 10_000;

    public ContractChannels Channels(string content) => EventDocument.Of(content) is { } document
        ? new ChannelWalk(document, Math.Min(content.Length + FieldAllowance, FieldLimit)).Channels()
        : throw new ContractNotReadableException(ContractNotReadableReason.NeitherOpenApiNorAsyncApi);
}
