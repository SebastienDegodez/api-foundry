using Foundry.Application.TeamSpace;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>Adapter of <see cref="ITeamRepositoryReads"/>: reads the settings and the bindings, decides nothing.</summary>
internal sealed class TeamRepositoryReads(ITeamRepositoriesGateway settings, ITeamBindings bindings) : ITeamRepositoryReads
{
    public ValueTask<AllowedRepositories> SettingsOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        settings.RepositoriesAsync(teamSpaceId, cancellationToken);

    public ValueTask<BoundRepositories> BoundToAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        bindings.RepositoriesOfAsync(teamSpaceId, cancellationToken);
}
