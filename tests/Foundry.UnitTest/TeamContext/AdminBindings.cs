using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.TeamContext;

namespace Foundry.UnitTest.TeamContext;

/// <summary>
/// Test bindings: an administrator who bound each team space to exactly the repositories its settings name, so that a test
/// about something else reaches what the team declares.
/// </summary>
internal static class AdminBindings
{
    /// <summary>The team space's settings as a gateway, from a function of the team space.</summary>
    public static ITeamRepositoriesGateway Settings(Func<TeamSpaceId, AllowedRepositories> repositories) => new FunctionSettings(repositories);

    /// <summary>The team space's administrator bindings as a gateway, from a function of the team space.</summary>
    public static ITeamBindings Bindings(Func<TeamSpaceId, BoundRepositories> bound) => new FunctionBindings(bound);

    /// <summary>Each team space bound to the repositories its settings name.</summary>
    public static ITeamBindings SameAs(ITeamRepositoriesGateway settings) =>
        Bindings(teamSpace => new BoundRepositories(settings.Repositories(teamSpace).Names()
            .Select(repository => new RepositoryScope(repository.Forge, repository.Value))));

    /// <summary>Repository access for a team whose settings name these repositories, each also bound by the administrator.</summary>
    public static ITeamRepositoryReads DeclaredAndBound(ITeamRepositoriesGateway settings) => new TeamRepositoryReads(settings,
            SameAs(settings));

    private sealed class FunctionSettings(Func<TeamSpaceId, AllowedRepositories> repositories) : ITeamRepositoriesGateway
    {
        public ValueTask<AllowedRepositories> RepositoriesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(Repositories(teamSpaceId));

        public AllowedRepositories Repositories(TeamSpaceId teamSpaceId) => repositories(teamSpaceId);
    }

    private sealed class FunctionBindings(Func<TeamSpaceId, BoundRepositories> bound) : ITeamBindings
    {
        public BoundRepositories RepositoriesOf(TeamSpaceId teamSpaceId) => bound(teamSpaceId);
    }
}
