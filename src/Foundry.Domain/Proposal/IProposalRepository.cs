using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>Loads and saves a proposal within its team space (P-I4).</summary>
public interface IProposalRepository
{
    Proposal? Find(ProposalId id, TeamSpaceId teamSpaceId);

    void Save(Proposal proposal);

    IReadOnlyList<Proposal> AllIn(TeamSpaceId teamSpaceId);
}
