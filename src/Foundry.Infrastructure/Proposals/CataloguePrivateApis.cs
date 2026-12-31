using Foundry.Application.Catalogue.Published;
using Foundry.Application.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Proposals;

/// <summary>Proposal's port <see cref="IPrivateApis"/> answered by the catalogue's published query <see cref="ITeamSpaceApis"/>.</summary>
internal sealed class CataloguePrivateApis(ITeamSpaceApis catalogue) : IPrivateApis
{
    public Task<IReadOnlySet<ApiName>> PrivateToOthersThanAsync(TeamSpaceId teamSpace, CancellationToken cancellationToken) =>
        catalogue.PrivateToOthersAsync([teamSpace], cancellationToken);
}
