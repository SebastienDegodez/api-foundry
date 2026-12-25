using Foundry.Application.Design;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// Test design's port <see cref="ITeamRepositoryBindings"/> answered by Team context's published query
/// <see cref="ITeamSpaceBindings"/> (E1.1, §11 Isolation): the read is delegated to it.
/// </summary>
internal sealed class TeamRepositoryBindings(ITeamSpaceBindings bindings) : ITeamRepositoryBindings
{
    public ValueTask<bool> CoversAsync(TeamSpaceId teamSpaceId, RepositoryName repository, CancellationToken cancellationToken) =>
        bindings.CoversAsync(teamSpaceId, repository, cancellationToken);
}
