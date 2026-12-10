using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>Loads and keeps the proposed contracts of a team space (P-I4, FR-107).</summary>
public interface IProposedContractRepository
{
    IReadOnlyList<ProposedContract> AllIn(TeamSpaceId teamSpaceId);
}
