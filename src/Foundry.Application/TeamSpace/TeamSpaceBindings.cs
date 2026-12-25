using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// The implementation of <see cref="ITeamSpaceBindings"/>: the repositories an administrator bound to a team space decide
/// whether it covers a repository (E1.1, §11 Isolation). No entry point: the downstream adapter of Test design calls it
/// through the interface.
/// </summary>
public sealed class TeamSpaceBindings(ITeamBindings bindings) : ITeamSpaceBindings
{
    public async ValueTask<bool> CoversAsync(TeamSpaceId teamSpaceId, RepositoryName repository, CancellationToken cancellationToken) =>
        (await bindings.RepositoriesOfAsync(teamSpaceId, cancellationToken)).Covers(repository);
}
