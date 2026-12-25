using Foundry.Application.TeamSpace;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.UnitTest.FirstLaunch;

/// <summary>The instance's administrator settings, in memory: the repositories bound to each team space, and the journal of the first launches.</summary>
internal sealed class InMemoryTeamBindings : ITeamBindings, ISetupJournalGateway
{
    private readonly Dictionary<TeamSpaceId, List<RepositoryScope>> scopes = [];
    private readonly List<string> journal = [];

    public void Bind(TeamSpaceId teamSpaceId, RepositoryScope scope)
    {
        if (!scopes.TryGetValue(teamSpaceId, out var bound))
        {
            bound = scopes[teamSpaceId] = [];
        }
        bound.Add(scope);
    }

    public IReadOnlyList<string> Journaled() => [.. journal];

    public ValueTask<BoundRepositories> RepositoriesOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        new(new BoundRepositories(scopes.GetValueOrDefault(teamSpaceId) ?? []));

    public void Record(TeamSpaceId teamSpaceId, SetupAuthor author, TeamSetup setup) =>
        journal.Add($"{teamSpaceId.Value} {author.Name} {setup.Contracts.Repository.Value}");

    public ValueTask RecordAsync(TeamSpaceId teamSpaceId, SetupAuthor author, TeamSetup setup, CancellationToken cancellationToken)
    {
        Record(teamSpaceId, author, setup);
        return ValueTask.CompletedTask;
    }
}
