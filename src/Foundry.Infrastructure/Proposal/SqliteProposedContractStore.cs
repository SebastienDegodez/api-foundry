using Foundry.Application.Shared.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Proposal;

/// <summary>The contracts proposed from the traffic of every team space in the SQLite database of the instance (FR-107).</summary>
public sealed class SqliteProposedContractStore(SqliteStateDatabase database) : IProposedContractRepository, IProposedContractSpacesGateway
{
    private readonly SqliteStateDatabase database = database;

    public ProposedContract? Find(ProposedContractId id, TeamSpaceId teamSpaceId) => null;

    public void Save(ProposedContract contract)
    {
    }

    public IReadOnlyList<ProposedContract> AllIn(TeamSpaceId teamSpaceId) => [];

    public IReadOnlyList<TeamSpaceId> TeamSpaces() => [];
}
