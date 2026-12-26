using Foundry.Application.Shared;
using Foundry.Application.TeamSpace;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>Team context's <see cref="IAssignmentSources"/>: the spaces told by Access, the APIs and their partners by the Catalogue, the repositories by their journal. It decides nothing.</summary>
internal sealed class AssignmentSources(IKnownTeamSpaces spaces, IAssignableApis apis, IKeptRepositoriesGateway repositories) : IAssignmentSources
{
    public Task<bool> KnowsAsync(TeamSpaceId space, CancellationToken cancellationToken) => spaces.KnowsAsync(space, cancellationToken);

    public Task<AssignableApis> ApisAsync(IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken) => apis.ReadAsync(teams, cancellationToken);

    public Task<IReadOnlyList<NamedPartner>> PartnersOfAsync(ApiName api, CancellationToken cancellationToken) => apis.PartnersOfAsync(api, cancellationToken);

    public async Task<RepositoryOwners> RepositoryOwnersAsync(CancellationToken cancellationToken) => (await repositories.ReadAsync(cancellationToken)).Owners();
}
