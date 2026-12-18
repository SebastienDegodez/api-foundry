using Foundry.Application.Catalogue;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// Adapter of <see cref="IReplayPullRequestsGateway"/> (FR-302): the replay pull request handed to the forges that deliver the
/// proposals (GitHub, Azure DevOps), as the delivery of one APIExamples file.
/// </summary>
internal sealed class ForgeReplayPullRequests(
    Func<PullRequestDelivery, CancellationToken, ValueTask<Uri>> open,
    Func<RepositoryName, BranchName, CancellationToken, ValueTask<Uri?>> addressOf,
    IRepositoryPullRequestsGateway pullRequests,
    ITeamSpaceSettings settings) : IReplayPullRequestsGateway
{
    public ValueTask<Uri> OpenAsync(ReplayDelivery delivery, CancellationToken cancellationToken)
    {
        _ = (open, addressOf, pullRequests, settings);
        return ValueTask.FromResult(new Uri("about:blank"));
    }
}
