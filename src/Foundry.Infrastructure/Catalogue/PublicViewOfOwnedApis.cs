using Foundry.Application.Catalogue;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The « public » view of the catalogue (A5.2), but the APIs no team owns now (A4.2, NFR-P07): without signing in, neither the index nor
/// the Markdown of an API tells such an API from one that does not exist. They stay in <paramref name="published"/>, the store the
/// projection writes, and are read again once a team owns them.
/// </summary>
internal sealed class PublicViewOfOwnedApis(IKeptPublicCatalogueGateway published, IApisShownOutsideGateway outside) : IKeptPublicCatalogueGateway
{
    public async Task<PublicCatalogueView?> ReadAsync(CancellationToken cancellationToken) =>
        (await published.ReadAsync(cancellationToken))?.Showing(await outside.ShownOutsideAsync(cancellationToken));
}
