using Foundry.Application.Catalogue;
using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The implementation of <see cref="IPartnerAccess"/> (A4.2): the catalogue as a partner may be told of it, without the private APIs, each
/// API owned as it would be, and the companies the journal of the openings opens each to. No entry point: Team context calls it through the interface.
/// </summary>
internal sealed class CataloguePartnerAccess(IKeptCatalogueGateway catalogue, IKeptPartnerDecisionsGateway decisions, IPartnerCompaniesGateway companies) : IPartnerAccess
{
    public async Task<PartnerLosses> ReadAsync(CancellationToken cancellationToken)
    {
        if (await catalogue.ReadAsync(cancellationToken) is not { } kept)
        {
            return (_, _) => [];
        }

        // A partner belongs to no team: an API private to its owner team (A5.2) is read by none.
        var told = kept.SeenBy([], await catalogue.PrivateApisAsync(cancellationToken));
        var opened = await PartnerOpeningsNow.ReadAsync(decisions, companies, cancellationToken);
        return (ownerOf, assigned) => [.. told.LeftUnownedUnder(ownerOf, assigned).Select(api => new LostPartnerAccess(api, opened(api))).Where(lost => lost.Partners.Count > 0)];
    }
}
