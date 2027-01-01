using Foundry.Application.Catalogue.Published;
using Foundry.Application.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Proposals;

/// <summary>Proposal's port <see cref="IApisOfTeamSpace"/> answered by the catalogue's published query <see cref="ITeamSpaceApis"/>.</summary>
internal sealed class CatalogueApisOfTeamSpace(ITeamSpaceApis catalogue) : IApisOfTeamSpace
{
    public Task<IReadOnlyList<ApiName>> OwnedByAsync(TeamSpaceId space, CancellationToken cancellationToken) => catalogue.OwnedByAsync(space, [space], cancellationToken);
}
