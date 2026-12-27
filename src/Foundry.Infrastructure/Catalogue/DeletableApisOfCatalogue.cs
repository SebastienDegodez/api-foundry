using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>The implementation of <see cref="IDeletableApisGateway"/> (A2.9): the whole catalogue of the last pass, each API owned as it is now, and the companies the journal of the openings opens each to.</summary>
internal sealed class DeletableApisOfCatalogue(IKeptCatalogueGateway whole, IKeptPartnerDecisionsGateway decisions, IPartnerCompaniesGateway companies) : IDeletableApisGateway
{
    public async Task<DeletableApis> ReadAsync(CancellationToken cancellationToken)
    {
        var kept = await whole.ReadAsync(cancellationToken) ?? InternalCatalogue.Of([], DateTimeOffset.MinValue);
        return new(kept, await whole.PrivateApisAsync(cancellationToken), await PartnerOpeningsNow.ReadAsync(decisions, companies, cancellationToken));
    }
}
