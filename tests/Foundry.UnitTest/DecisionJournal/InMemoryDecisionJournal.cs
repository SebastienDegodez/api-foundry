using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.DecisionJournal;

/// <summary>
/// In-memory decision journal of the acceptance tests (internal gateway, in-memory by policy): one list per team space, in
/// the order decisions were kept.
/// </summary>
internal sealed class InMemoryDecisionJournal : IDecisionJournalGateway
{
    private readonly Dictionary<TeamSpaceId, List<ProposalItemDecided>> journals = [];

    public void Record(TeamSpaceId teamSpaceId, ProposalItemDecided decided)
    {
        if (!journals.TryGetValue(teamSpaceId, out var journal))
        {
            journal = journals[teamSpaceId] = [];
        }

        journal.Add(decided);
    }

    public IReadOnlyList<ProposalItemDecided> Decisions(TeamSpaceId teamSpaceId) =>
        journals.TryGetValue(teamSpaceId, out var journal) ? [.. journal] : [];

    public ValueTask RecordAsync(TeamSpaceId teamSpaceId, ProposalItemDecided decided, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Record(teamSpaceId, decided);
        return ValueTask.CompletedTask;
    }

    public ValueTask<IReadOnlyList<ProposalItemDecided>> DecisionsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        ValueTask.FromResult(Decisions(teamSpaceId));
}
