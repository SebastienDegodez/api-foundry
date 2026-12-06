using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.TeamContext;

/// <summary>
/// Whether a team space may reach a repository (E1.1, E1.5, E5.6, §11 Isolation): the question Test design asks before
/// reading a contract and Proposal and decision before opening a pull request, before any forge is asked. Both the team's
/// settings must name the repository and an administrator must have bound it to the team space: a team naming someone
/// else's repository in its own settings reaches nothing. Published by Team context; deny by default.
/// </summary>
public sealed class RepositoryAccess(ITeamRepositoriesGateway teamRepositories, ITeamBindings bindings)
{
    public bool Allows(TeamSpaceId teamSpaceId, RepositoryName repository) =>
        teamRepositories.Repositories(teamSpaceId).Allows(repository)
            && bindings.RepositoriesOf(teamSpaceId).Covers(repository);
}
