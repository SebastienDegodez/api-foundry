using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>
/// What a forge receives to open a pull request (E1.5): its branches and its change, the files and the title and
/// body; for a proposal, its approved snapshot is their only source (P-I7).
/// </summary>
public sealed record PullRequestDelivery(PullRequestBranches Branches, PullRequestChange Change)
{
    public static PullRequestDelivery Of(RepositoryBranch @base, ProposalId proposal, ApprovedSnapshot snapshot)
    {
        return new PullRequestDelivery(new PullRequestBranches(@base, snapshot.DeliveryBranch(proposal)),
            new PullRequestChange(CommitFiles.Of(snapshot.Files()), snapshot.Description()));
    }

    public static PullRequestDelivery Of(RepositoryBranch @base, RevisedFile file, PullRequestText description)
    {
        return new PullRequestDelivery(new PullRequestBranches(@base, file.Branch()),
            new PullRequestChange(file.Commit(), description));
    }

    /// <summary>The same change on a branch of this evolution alone: two agents may ask for the same change, and each has its pull request.</summary>
    public PullRequestDelivery For(EvolutionId evolution)
    {
        const int digits = 8;
        return this with { Branches = Branches with { Head = new BranchName($"{Branch().Value}-{evolution.Value[..digits]}") } };
    }

    public RepositoryBranch Base()
    {
        return Branches.Base;
    }

    public BranchName Branch()
    {
        return Branches.Head;
    }

    public ProposedFiles Files()
    {
        return Change.Commit.Files;
    }

    public ValueList<BaseFile> Expected()
    {
        return Change.Commit.Expected;
    }

    public PullRequestText Description()
    {
        return Change.Description;
    }
}
