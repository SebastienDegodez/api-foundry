using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// The implementation of <see cref="ITeamSpaceRepositoryReads"/>: answers with the reads of Team context
/// (<see cref="ITeamRepositoryReads"/>) as plain records. No entry point: the downstream adapters of Test design and
/// Proposal call it through the interface.
/// </summary>
public sealed class TeamSpaceRepositoryReads(ITeamRepositoryReads reads) : ITeamSpaceRepositoryReads
{
    public async ValueTask<IReadOnlyList<RepositoryName>> NamedRepositoriesOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        (await reads.SettingsOfAsync(teamSpaceId, cancellationToken)).Names();

    public async ValueTask<IReadOnlyList<PublishedRepositoryScope>> BoundScopesOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        [.. (await reads.BoundToAsync(teamSpaceId, cancellationToken)).Scopes().Select(scope => new PublishedRepositoryScope(scope.Forge, scope.Pattern))];
}
