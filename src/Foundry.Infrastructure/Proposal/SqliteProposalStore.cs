using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Proposal;

/// <summary>The proposals of every team space in the SQLite database of the instance (EP-008-S06).</summary>
public sealed class SqliteProposalStore(SqliteStateDatabase database) : IProposalRepository, IKeptProposalsGateway
{
    private readonly SqliteStateDatabase database = database;

    public Domain.Proposal.Proposal? Find(ProposalId id, TeamSpaceId teamSpaceId) => null;

    public void Save(Domain.Proposal.Proposal proposal)
    {
    }

    public IReadOnlyList<Domain.Proposal.Proposal> AllIn(TeamSpaceId teamSpaceId) => [];

    public IReadOnlyList<TeamSpaceId> TeamSpaces() => [];

    public void ForgetSubmittedBefore(TeamSpaceId teamSpaceId, DateTimeOffset oldestKept)
    {
    }
}
