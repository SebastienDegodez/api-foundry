using Foundry.Application.Catalogue.Published;
using Foundry.Application.Shared;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>The APIs of a team space for the rights on a single one (A2.9): an API deleted now is named to nobody, whatever right was given on it, which holds again once it is restored.</summary>
internal sealed class TeamSpaceApisWithoutDeleted(ITeamSpaceApis apis, IDeletedApis deletions) : ITeamSpaceApis
{
    public Task<IReadOnlyList<ApiName>> OwnedByAsync(TeamSpaceId space, IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken) =>
        apis.OwnedByAsync(space, teams, cancellationToken);

    public async Task<IReadOnlySet<ApiName>> HiddenFromAsync(IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken) =>
        (await apis.HiddenFromAsync(teams, cancellationToken)).Union(await deletions.DeletedAsync(cancellationToken)).ToHashSet();

    public Task<IReadOnlySet<ApiName>> PrivateToOthersAsync(IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken) =>
        apis.PrivateToOthersAsync(teams, cancellationToken);
}
