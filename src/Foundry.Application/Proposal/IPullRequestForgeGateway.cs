using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Gateway to the forge a pull request is opened on (E1.5): « Open this pull request: these files in one commit on a new
/// branch from this base, with this title and body. » Port of the Java <c>PullRequestForge</c>.
/// </summary>
public interface IPullRequestForgeGateway
{
    OpenedPullRequest Open(PullRequestDelivery delivery);
}
