using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>Gateway to what each team space opened: « Remember that this team space opened this pull request. », then « Which one did it open under this name? »</summary>
public interface IOpenedPullRequestsGateway
{
    Task RememberAsync(TeamSpaceId teamSpaceId, TeamPullRequest opened, CancellationToken cancellationToken);

    /// <summary>The pull request of this name; none when this team space opened none, whatever another one did.</summary>
    Task<TeamPullRequest?> FindAsync(TeamSpaceId teamSpaceId, PullRequestId id, CancellationToken cancellationToken);
}
