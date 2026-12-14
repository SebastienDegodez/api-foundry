using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.DeliveredExamples;

/// <summary>
/// In-memory delivered examples journal of the acceptance tests (internal gateway, in-memory by policy): the openings and
/// the settlements of each team space, in the order they were kept; a pull request settles once.
/// </summary>
internal sealed class InMemoryDeliveredExamplesJournal : IDeliveredExamplesJournalGateway
{
    private readonly Dictionary<TeamSpaceId, List<ExamplePullRequestOpened>> openings = [];
    private readonly Dictionary<TeamSpaceId, List<PullRequestSettled>> settlements = [];

    public void Record(TeamSpaceId teamSpaceId, ExamplePullRequestOpened opened) => Of(openings, teamSpaceId).Add(opened);

    public bool Settle(TeamSpaceId teamSpaceId, PullRequestSettled settled)
    {
        var kept = Of(settlements, teamSpaceId);
        if (kept.Exists(other => other.Address == settled.Address))
        {
            return false;
        }

        kept.Add(settled);
        return true;
    }

    public ExampleDeliveries Journal(TeamSpaceId teamSpaceId) =>
        new(openings.GetValueOrDefault(teamSpaceId, []), settlements.GetValueOrDefault(teamSpaceId, []));

    public IReadOnlyList<TeamSpaceId> TeamSpaces() => [.. openings.Keys];

    public ValueTask RecordAsync(TeamSpaceId teamSpaceId, ExamplePullRequestOpened opened, CancellationToken cancellationToken)
    {
        Record(teamSpaceId, opened);
        return ValueTask.CompletedTask;
    }

    public ValueTask<bool> SettleAsync(TeamSpaceId teamSpaceId, PullRequestSettled settled, CancellationToken cancellationToken) =>
        ValueTask.FromResult(Settle(teamSpaceId, settled));

    public ValueTask<ExampleDeliveries> JournalAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        ValueTask.FromResult(Journal(teamSpaceId));

    public ValueTask<IReadOnlyList<TeamSpaceId>> TeamSpacesAsync(CancellationToken cancellationToken) => ValueTask.FromResult(TeamSpaces());

    private static List<T> Of<T>(Dictionary<TeamSpaceId, List<T>> lines, TeamSpaceId teamSpaceId)
    {
        if (!lines.TryGetValue(teamSpaceId, out var kept))
        {
            kept = lines[teamSpaceId] = [];
        }

        return kept;
    }
}
