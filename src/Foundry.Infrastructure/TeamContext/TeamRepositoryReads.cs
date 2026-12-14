using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>Adapter of <see cref="ITeamRepositoryReads"/>: reads the settings and the bindings, decides nothing.</summary>
internal sealed class TeamRepositoryReads(ITeamRepositoriesGateway settings, ITeamBindings bindings) : ITeamRepositoryReads
{
    public AllowedRepositories SettingsOf(TeamSpaceId teamSpaceId) => settings.Repositories(teamSpaceId);

    public ValueTask<AllowedRepositories> SettingsOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        settings.RepositoriesAsync(teamSpaceId, cancellationToken);

    public BoundRepositories BoundTo(TeamSpaceId teamSpaceId) => bindings.RepositoriesOf(teamSpaceId);
}
