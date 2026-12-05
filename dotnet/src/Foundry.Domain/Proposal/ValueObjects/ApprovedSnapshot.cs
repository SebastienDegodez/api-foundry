using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>
/// What was checked and frozen at approval (P-I2, P-I5): the content without the examples of rejected items and its
/// pull request text, edited or generated (P-I6). The only source of what leaves Foundry.
/// </summary>
public sealed record ApprovedSnapshot(DeliveryContent Content)
{
    public ArchiveName ArchiveName()
    {
        return Content.ArchiveName();
    }

    public ProposedFiles Files()
    {
        return Content.Files();
    }

    public PullRequestText Description()
    {
        return Content.Description;
    }

    public BranchName DeliveryBranch(ProposalId proposal)
    {
        return Content.DeliveryBranch(proposal);
    }
}
