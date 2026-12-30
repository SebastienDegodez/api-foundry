using Foundry.Application.Catalogue;

namespace Foundry.Api.Catalogue;

/// <summary>
/// The page of a channel of an Events API as JSON (FR-101, FR-103): the API and its version, the operation as Microcks names it, what Foundry
/// could read of it (<c>reading</c>), the channel (<c>null</c> unless it is read) and the servers it is on.
/// </summary>
internal sealed record EventChannelView(
    string Api, string Version, string Operation, ChannelReading Reading, CatalogueChannel? Channel, IReadOnlyList<CatalogueServer> Servers)
{
    public static EventChannelView Of(EventChannelViewModel page) =>
        new(page.Api.Name.Value, page.Api.Version.Value, page.Operation, page.Reading, page.Channel, page.Servers);
}
