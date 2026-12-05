using Foundry.Domain.Languages;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Languages;

/// <summary>Port: the proposals of the team spaces, read and kept by identifier and team space.</summary>
public interface IProposals
{
    Proposal? Find(ProposalId proposalId, TeamSpaceId teamSpaceId);

    void Save(ProposalId proposalId, TeamSpaceId teamSpaceId, Proposal proposal);
}
