using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.DecisionJournal;

/// <summary>
/// In-memory decision journal of the acceptance tests (internal gateway, in-memory by policy): one list per team space, in
/// the order decisions were kept. Port of InMemoryDecisionJournal.java.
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
}
