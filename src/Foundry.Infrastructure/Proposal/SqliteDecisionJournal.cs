using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Proposal;

/// <summary>The decision journal of every team space in the SQLite database of the instance (E1.13).</summary>
public sealed class SqliteDecisionJournal(SqliteStateDatabase database) : IDecisionJournalGateway
{
    private readonly SqliteStateDatabase database = database;

    public void Record(TeamSpaceId teamSpaceId, ProposalItemDecided decided)
    {
    }

    public IReadOnlyList<ProposalItemDecided> Decisions(TeamSpaceId teamSpaceId) => [];
}
