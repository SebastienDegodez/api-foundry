using Foundry.Application.Catalogue;

namespace Foundry.Api.Catalogue;

/// <summary>
/// The page of a channel of an Events API as JSON (FR-101, FR-103): the API and its version, the operation as Microcks names it, what Foundry
/// could read of it (<c>reading</c>), the channel (<c>null</c> unless it is read) the servers it is on,
/// its address in the console of Microcks and its mock (FR-104, FR-105): <c>null</c> until a pass keeps it.
/// </summary>
internal sealed record EventChannelView(
    string Api, string Version, string Operation, ChannelReading Reading, CatalogueChannel? Channel, IReadOnlyList<CatalogueServer> Servers,
    string? MicrocksUrl, EventMockViewModel? Mock)
{
    public static EventChannelView Of(EventChannelViewModel page) =>
        new(page.Api.Name.Value, page.Api.Version.Value, page.Operation, page.Reading, page.Channel, page.Servers, page.MicrocksUrl, page.Mock);
}
