using System.Collections.Concurrent;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Proposals;

/// <summary>
/// The decision journal of each team space in the replica's memory, in the order recorded. The <c>decisions.jsonl</c>
/// file of each team space (<c>foundry.decisions.directory</c>) is not ported yet: a restart forgets the journal.
/// </summary>
public sealed class InMemoryDecisionJournal : IDecisionJournalGateway
{
    private readonly ConcurrentDictionary<TeamSpaceId, List<ProposalItemDecided>> journals = new();

    public void Record(TeamSpaceId teamSpaceId, ProposalItemDecided decided)
    {
        var journal = journals.GetOrAdd(teamSpaceId, _ => []);
        lock (journal)
        {
            journal.Add(decided);
        }
    }

    public IReadOnlyList<ProposalItemDecided> Decisions(TeamSpaceId teamSpaceId)
    {
        if (!journals.TryGetValue(teamSpaceId, out var journal))
        {
            return [];
        }

        lock (journal)
        {
            return [.. journal];
        }
    }
}
