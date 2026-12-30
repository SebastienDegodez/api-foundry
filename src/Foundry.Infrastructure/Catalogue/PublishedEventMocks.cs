using Foundry.Application.Catalogue;
using Foundry.Application.Design.Published;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The mock Test design publishes of an Events API, translated into the catalogue's own records, within what a page can show. The
/// channels come first, those of all the examples, each once, a hundred for an operation: whether Microcks sends and where never depends on
/// the examples kept. Then fifty examples for an operation, half a million characters for the API. What is beyond is left out whole, and counted.
/// </summary>
internal sealed class PublishedEventMocks
{
    private const int MostChannels = 100;
    private const int MostOfAnOperation = 50;
    private const long MostCharacters = 500_000;

    private long taken;

    internal static CatalogueEventMocks Of(EventMocks mocks)
    {
        var kept = new PublishedEventMocks();
        return new CatalogueEventMocks(
            mocks.Component.Enabled,
            mocks.Component.Intervals,
            [.. mocks.Component.Brokers.Select(broker => new CatalogueEventBroker(broker.Protocol, broker.Address))],
            [.. mocks.Operations.Select(kept.Operation)]);
    }

    private CatalogueEventMock Operation(EventOperationMock mock)
    {
        List<string> channels = [.. mock.Examples.Select(example => example.Channel).OfType<string>().Distinct()];
        List<CatalogueEventExample> examples = [.. mock.Examples.Take(MostOfAnOperation).Where(Fits).Select(Example)];
        return new CatalogueEventMock(mock.Operation, mock.EverySeconds, mock.Protocols, [.. channels.Take(MostChannels)], examples)
        {
            OnRequest = mock.OnRequest,
            LeftOut = mock.Examples.Count - examples.Count,
            ChannelsLeftOut = Math.Max(0, channels.Count - MostChannels),
        };
    }

    /// <summary>Whether the example still fits, counted when it does: one too large leaves room for a smaller one.</summary>
    private bool Fits(EventMockExample example)
    {
        var weight = example.Name.Length + example.Content.Length + example.Headers.Sum(header => (long)header.Key.Length + header.Value.Length);
        if (taken + weight > MostCharacters)
        {
            return false;
        }

        taken += weight;
        return true;
    }

    private static CatalogueEventExample Example(EventMockExample example) =>
        new(example.Name, [.. example.Headers.Select(header => new CatalogueEventHeader(header.Key, header.Value))], example.Content)
        {
            OfContract = example.OfContract,
        };
}
