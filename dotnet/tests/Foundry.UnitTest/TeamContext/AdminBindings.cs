using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.UnitTest.TeamContext;

/// <summary>
/// Test bindings: an administrator who bound each team space to exactly the repositories its settings name, so that a
/// test about something else reaches what the team declares. Port of AdminBindings.java.
/// </summary>
internal static class AdminBindings
{
    /// <summary>Each team space bound to the repositories its settings name.</summary>
    public static ITeamBindings SameAs(ITeamRepositoriesGateway settings) => new SameBindings(settings);

    /// <summary>Repository access for a team whose settings name these repositories, each also bound by the administrator.</summary>
    public static RepositoryAccess DeclaredAndBound(ITeamRepositoriesGateway settings) => new(settings, SameAs(settings));

    private sealed class SameBindings(ITeamRepositoriesGateway settings) : ITeamBindings
    {
        public BoundRepositories RepositoriesOf(TeamSpaceId teamSpaceId) =>
            new(settings.Repositories(teamSpaceId).Names().Select(repository => new RepositoryScope(repository.Forge, repository.Value)));
    }
}
