using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Refusal: the forge does not open the pull request for a reason of its own (an active pull request already exists from
/// that branch, or the branch is gone); the branch Foundry created for it is deleted. Carries the forge and the branch.
/// </summary>
public sealed class PullRequestRefusedException : Exception
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "PullRequestRefused";

    public PullRequestRefusedException(Forge forge, BranchName branch)
        : base(Reason)
    {
        Forge = forge;
        Branch = branch;
    }

    public Forge Forge { get; }

    public BranchName Branch { get; }
}
