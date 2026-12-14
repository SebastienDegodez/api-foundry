using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Gateway to the forge a pull request is opened on (E1.5): « Open this pull request: these files in one commit on a new
/// branch from this base, with this title and body. »
/// </summary>
public interface IPullRequestForgeGateway
{
    OpenedPullRequest Open(PullRequestDelivery delivery);

    /// <summary>The async twin of <see cref="Open"/>: the same pull request, opened without blocking.</summary>
    ValueTask<OpenedPullRequest> OpenAsync(PullRequestDelivery delivery, CancellationToken cancellationToken);
}
