using Foundry.Application.TeamSpace;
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
    public static IInMemoryRepositories Settings(Func<TeamSpaceId, AllowedRepositories> repositories) => new FunctionSettings(repositories);

    /// <summary>The team space's administrator bindings as a gateway, from a function of the team space.</summary>
    public static ITeamBindings Bindings(Func<TeamSpaceId, BoundRepositories> bound) => new FunctionBindings(bound);

    /// <summary>Each team space bound to the repositories its settings name.</summary>
    public static ITeamBindings SameAs(IInMemoryRepositories settings) =>
        Bindings(teamSpace => new BoundRepositories(settings.Repositories(teamSpace).Names()
            .Select(repository => new RepositoryScope(repository.Forge, repository.Value))));

    /// <summary>Repository access for a team whose settings name these repositories, each also bound by the administrator.</summary>
    public static RepositoryReads DeclaredAndBound(IInMemoryRepositories settings) => new(new TeamRepositoryReads(settings,
            SameAs(settings)));

    private sealed class FunctionSettings(Func<TeamSpaceId, AllowedRepositories> repositories) : IInMemoryRepositories
    {
        public ValueTask<AllowedRepositories> RepositoriesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(Repositories(teamSpaceId));

        public AllowedRepositories Repositories(TeamSpaceId teamSpaceId) => repositories(teamSpaceId);
    }

    private sealed class FunctionBindings(Func<TeamSpaceId, BoundRepositories> bound) : ITeamBindings
    {
        public ValueTask<BoundRepositories> RepositoriesOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => ValueTask.FromResult(bound(teamSpaceId));
    }
}

/// <summary>
/// The settings of a team space, which a test double also answers in memory: the bindings of the administrator, held in
/// memory by the instance, are derived from them without waiting on anything.
/// </summary>
internal interface IInMemoryRepositories : ITeamRepositoriesGateway
{
    AllowedRepositories Repositories(TeamSpaceId teamSpaceId);
}
