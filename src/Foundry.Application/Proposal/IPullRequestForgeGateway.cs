using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Gateway to the forge a pull request is opened on (E1.5): « Open this pull request: these files in one commit on a new
/// branch from this base, with this title and body. », and « Where is the pull request opened from this branch? »
/// </summary>
public interface IPullRequestForgeGateway
{
    /// <summary>Opens that pull request on the forge, without blocking.</summary>
    ValueTask<OpenedPullRequest> OpenAsync(PullRequestDelivery delivery, CancellationToken cancellationToken);

    /// <summary>
    /// The address of the last pull request opened on that repository from that branch, whatever became of it; none when
    /// the forge holds none. Read-only, without blocking.
    /// </summary>
    ValueTask<Uri?> AddressOfAsync(RepositoryName repository, BranchName head, CancellationToken cancellationToken);
}
