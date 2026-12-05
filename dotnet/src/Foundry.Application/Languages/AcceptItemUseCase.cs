using Foundry.Domain.Languages;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Languages;

/// <summary>Accepts the example of an operation of a proposal.</summary>
public sealed class AcceptItemUseCase(IProposals proposals)
{
    public void Accept(ProposalId proposalId, TeamSpaceId teamSpaceId, OperationKey operation)
    {
        var proposal = proposals.Find(proposalId, teamSpaceId) ?? throw new ProposalNotFoundException(proposalId);
        proposal.Accept(operation);
        proposals.Save(proposalId, teamSpaceId, proposal);
    }
}
