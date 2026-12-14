using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Catalogue;

/// <summary>
/// The divergence decisions of each team space in the scenarios of the catalogue's divergences, in memory: the journal a
/// team space appends to when a person decides on a divergence, read in the order kept. The file journal is proven by its
/// own tests (FileDivergenceDecisionJournalTests).
/// </summary>
internal sealed class DecidedDivergences : IDivergenceDecisionJournalGateway
{

    public ValueTask<bool> RecordAsync(TeamSpaceId teamSpaceId, DivergenceDecided decided, int limit, Func<IReadOnlyList<DivergenceDecided>, bool> admits, CancellationToken cancellationToken) =>
        ValueTask.FromResult(Record(teamSpaceId, decided, limit, admits));

    public ValueTask<IReadOnlyList<DivergenceDecided>> DecisionsAsync(TeamSpaceId teamSpaceId, int limit, CancellationToken cancellationToken) =>
        ValueTask.FromResult(Decisions(teamSpaceId, limit));
    private readonly Dictionary<TeamSpaceId, List<DivergenceDecided>> journals = [];

    public bool Record(TeamSpaceId teamSpaceId, DivergenceDecided decided, int limit, Func<IReadOnlyList<DivergenceDecided>, bool> admits)
    {
        if (!journals.TryGetValue(teamSpaceId, out var journal))
        {
            journals[teamSpaceId] = journal = [];
        }

        if (!admits(journal))
        {
            return false;
        }

        journal.Add(decided);
        return true;
    }

    public IReadOnlyList<DivergenceDecided> Decisions(TeamSpaceId teamSpaceId, int limit) =>
        [.. (journals.GetValueOrDefault(teamSpaceId) ?? []).Take(limit)];
}
