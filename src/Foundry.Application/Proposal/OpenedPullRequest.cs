using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Read model: the pull request a forge opened, its address and its branch, and, when the forge named them, its number
/// and the commit Foundry pushed (E4.3).
/// </summary>
public sealed record OpenedPullRequest(Uri Address, BranchName Branch, PullRequestPin? Pin)
{
    /// <summary>A pull request whose number and pushed commit are not known.</summary>
    public OpenedPullRequest(Uri address, BranchName branch)
        : this(address, branch, null)
    {
    }
}
