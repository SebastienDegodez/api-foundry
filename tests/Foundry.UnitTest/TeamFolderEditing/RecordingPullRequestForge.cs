using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;

namespace Foundry.UnitTest.TeamFolderEditing;

/// <summary>
/// In-memory delivery port of the acceptance tests: it records each pull request it opens. The GitHub and Azure DevOps
/// adapters are proven against the forges simulated by Microcks. Port of RecordingPullRequestForge.java.
/// </summary>
internal sealed class RecordingPullRequestForge : IPullRequestForgeGateway
{
    private readonly List<Domain.Proposal.PullRequestDelivery> opened = [];

    public IReadOnlyList<Domain.Proposal.PullRequestDelivery> Opened() => [.. opened];

    public OpenedPullRequest Open(Domain.Proposal.PullRequestDelivery delivery)
    {
        opened.Add(delivery);
        return new OpenedPullRequest(
            new Uri("https://github.com/" + delivery.Base().Repository.Value + "/pull/" + opened.Count), delivery.Branch());
    }
}
