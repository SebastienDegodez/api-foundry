using Foundry.Domain.Languages;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Languages;

/// <summary>Retrieves a proposal for review, or <see cref="ProposalNotFoundException"/>.</summary>
public sealed class RetrieveProposalUseCase(IProposals proposals)
{
    public ProposalViewModel Retrieve(ProposalId proposalId, TeamSpaceId teamSpaceId)
    {
        var proposal = proposals.Find(proposalId, teamSpaceId) ?? throw new ProposalNotFoundException(proposalId);
        return new ProposalViewModel([.. proposal.Files.Select(file => new ProposedFileViewModel(file.Path, file.Content))]);
    }
}
