using Foundry.Domain.Languages;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Languages;

/// <summary>
/// Approves a proposal: refused with <see cref="ApprovalRefusedException"/> while an item awaits a decision (P-I1). The
/// refusal carries a reason and its parameter; the entry point writes it in each person's language.
/// </summary>
public sealed class ApproveProposalUseCase(IProposals proposals)
{
    public void Approve(ProposalId proposalId, TeamSpaceId teamSpaceId)
    {
        var proposal = proposals.Find(proposalId, teamSpaceId) ?? throw new ProposalNotFoundException(proposalId);
        proposal.Approve();
        proposals.Save(proposalId, teamSpaceId, proposal);
    }
}
