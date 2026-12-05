using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>What a proposal is about: the API, in its version, and the file-name stem.</summary>
public sealed record ProposalSubject(ApiIdentity Api, FileStem FileStem)
{
    internal BranchName DeliveryBranch(ProposalId proposal)
    {
        return FileStem.DeliveryBranch(proposal);
    }

    internal ArchiveName ArchiveName()
    {
        return FileStem.ArchiveName();
    }
}
