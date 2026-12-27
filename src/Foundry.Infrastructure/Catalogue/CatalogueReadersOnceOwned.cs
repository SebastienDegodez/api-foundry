using Foundry.Application.Catalogue;
using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The implementation of <see cref="IReadersOnceOwned"/>: the companies the journal of the openings opens each API to, read once for all of them,
/// and whether its visibility is public (A5.2). No entry point: Team context's adapter calls it through the port.
/// </summary>
internal sealed class CatalogueReadersOnceOwned(
    IKeptPartnerDecisionsGateway decisions, IPartnerCompaniesGateway companies, IKeptVisibilitiesGateway visibilities) : IReadersOnceOwned
{
    public async Task<ReadersOnceOwnedOf> ReadAsync(IReadOnlyCollection<ApiName> apis, CancellationToken cancellationToken)
    {
        var opened = await PartnerOpeningsNow.ReadAsync(decisions, companies, cancellationToken);
        var readers = new Dictionary<ApiName, ReadersOnceOwned>();
        foreach (var api in apis)
        {
            readers[api] = new ReadersOnceOwned(opened(api), (await visibilities.ReadAsync(api, cancellationToken)).Current == ApiVisibility.Public);
        }

        return api => readers[api];
    }
}
