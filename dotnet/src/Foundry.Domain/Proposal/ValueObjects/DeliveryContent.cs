using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>
/// What leaves Foundry on approval: the content, without the examples of rejected items, and the text of its pull
/// request (E1.10, E1.13).
/// </summary>
public sealed record DeliveryContent(ProposedContent Content, PullRequestText Description)
{
    public ProposedFiles Files()
    {
        return Content.Files();
    }

    internal BranchName DeliveryBranch(ProposalId proposal)
    {
        return Content.DeliveryBranch(proposal);
    }

    public ArchiveName ArchiveName()
    {
        return Content.ArchiveName();
    }
}
