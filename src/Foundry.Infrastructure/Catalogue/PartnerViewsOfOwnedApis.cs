using Foundry.Application.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The document of each partner company (FR-601), but the APIs no team owns now (A4.2, NFR-P07): every page, list, search, notice and
/// client contract of a partner is read from here, so that such an API answers them as one that does not exist, from the next call on.
/// They stay whole in <paramref name="views"/>, the store the pass writes, and are read again once a team owns them.
/// </summary>
internal sealed class PartnerViewsOfOwnedApis(IKeptPartnerCataloguesGateway views, IApisShownOutsideGateway outside) : IKeptPartnerCataloguesGateway
{
    public async Task<PartnerView?> ReadAsync(PartnerCompanyId company, CancellationToken cancellationToken) =>
        (await views.ReadAsync(company, cancellationToken))?.Showing(await outside.ShownOutsideAsync(cancellationToken));
}
