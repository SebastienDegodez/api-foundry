using Foundry.Application.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Proposal;

internal sealed class FileOpenedPullRequests : IOpenedPullRequestsGateway
{
    public Task RememberAsync(TeamSpaceId teamSpaceId, TeamPullRequest opened, CancellationToken cancellationToken) => Task.CompletedTask;

    public Task<TeamPullRequest?> FindAsync(TeamSpaceId teamSpaceId, PullRequestId id, CancellationToken cancellationToken) => Task.FromResult<TeamPullRequest?>(null);
}
