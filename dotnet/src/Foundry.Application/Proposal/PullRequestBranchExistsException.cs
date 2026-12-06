using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Refusal: the branch of the pull request already exists in the repository (a pull request of this proposal was already
/// opened); no pull request is opened.
/// </summary>
public sealed class PullRequestBranchExistsException : Exception
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "PullRequestBranchExists";

    public PullRequestBranchExistsException(BranchName branch)
        : base(Reason) => Branch = branch;

    public BranchName Branch { get; }
}
