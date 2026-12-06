using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Infrastructure.Pending;

/// <summary>
/// Stands for the repositories each team space's <c>config.yaml</c> allows (the <c>repositories</c> key Java's
/// <c>FileSystemTeamFolder</c> reads, not ported yet). Fails closed, deny by default: every team space reaches no
/// repository, so that no pull request of a team folder change is opened and no repository is listed.
/// </summary>
public sealed class PendingTeamRepositories : ITeamRepositoriesGateway
{
    public AllowedRepositories Repositories(TeamSpaceId teamSpaceId) => AllowedRepositories.None();
}
