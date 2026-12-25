using Foundry.Application.Design;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// Test design's port <see cref="IDesignRepositoryReads"/> answered by Team context's published query
/// <see cref="ITeamSpaceRepositoryReads"/> (§11 Isolation): the reads are translated, nothing is decided.
/// </summary>
internal sealed class DesignRepositoryReads(ITeamSpaceRepositoryReads reads) : IDesignRepositoryReads
{
    public async ValueTask<AllowedRepositories> SettingsOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        new(await reads.NamedRepositoriesOfAsync(teamSpaceId, cancellationToken));

    public async ValueTask<BoundRepositories> BoundToAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        new((await reads.BoundScopesOfAsync(teamSpaceId, cancellationToken)).Select(scope => new RepositoryScope(scope.Forge, scope.Pattern)));
}
