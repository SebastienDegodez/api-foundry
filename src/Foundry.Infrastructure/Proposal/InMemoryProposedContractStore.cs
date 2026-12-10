using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Proposal;

/// <summary>The proposed contracts kept in memory, for the scenarios of the use cases, as <see cref="InMemoryProposalStore"/>.</summary>
public sealed class InMemoryProposedContractStore : IProposedContractRepository
{
    private readonly IReadOnlyList<ProposedContract> kept = [];

    public IReadOnlyList<ProposedContract> AllIn(TeamSpaceId teamSpaceId) => kept;
}
