using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.TeamFolderEditing;

/// <summary>
/// In-memory delivery port of the acceptance tests: it records each pull request it opens. The GitHub and Azure DevOps
/// adapters are proven against the forges simulated by Microcks.
/// </summary>
internal sealed class RecordingPullRequestForge : IPullRequestForgeGateway
{
    private readonly List<Domain.Proposal.PullRequestDelivery> opened = [];

    public IReadOnlyList<Domain.Proposal.PullRequestDelivery> Opened() => [.. opened];

    public ValueTask<OpenedPullRequest> OpenAsync(Domain.Proposal.PullRequestDelivery delivery, CancellationToken cancellationToken) =>
        ValueTask.FromResult(Open(delivery));

    public OpenedPullRequest Open(Domain.Proposal.PullRequestDelivery delivery)
    {
        opened.Add(delivery);
        return new OpenedPullRequest(
            new Uri("https://github.com/" + delivery.Base().Repository.Value + "/pull/" + opened.Count), delivery.Branch());
    }

    public ValueTask<Uri?> AddressOfAsync(RepositoryName repository, BranchName head, CancellationToken cancellationToken)
    {
        var number = opened.FindLastIndex(delivery => delivery.Base().Repository == repository && delivery.Branch() == head) + 1;
        return ValueTask.FromResult(number == 0 ? null : new Uri("https://github.com/" + repository.Value + "/pull/" + number));
    }
}
