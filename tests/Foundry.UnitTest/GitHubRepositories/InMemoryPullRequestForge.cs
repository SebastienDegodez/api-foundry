using System.Globalization;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;

namespace Foundry.UnitTest.GitHubRepositories;

/// <summary>
/// In-memory delivery port of the acceptance tests: it records each pull request it opens. A GitHub App without
/// <c>contents:write</c> refuses before recording anything, as the GitHub adapter checks the installation's permissions
/// before any write (proven against GitHub simulated by Microcks by the entry point's integration tests).
/// </summary>
internal sealed class InMemoryPullRequestForge : IPullRequestForgeGateway
{
    private readonly List<Foundry.Domain.Proposal.PullRequestDelivery> opened = [];
    private bool contentsWritable = true;
    private MergeCommit? pushed;

    public void WithoutContentsWrite() => contentsWritable = false;

    /// <summary>The next pull requests are pinned by their number and this commit, as the forge pins them: the delivered examples are kept.</summary>
    public void Pushes(MergeCommit commit) => pushed = commit;

    public IReadOnlyList<Foundry.Domain.Proposal.PullRequestDelivery> Opened() => [.. opened];

    public ValueTask<Uri?> AddressOfAsync(Foundry.Domain.SharedKernel.RepositoryName repository, Foundry.Domain.SharedKernel.BranchName head, CancellationToken cancellationToken) =>
        ValueTask.FromResult<Uri?>(null);

    public ValueTask<OpenedPullRequest> OpenAsync(Foundry.Domain.Proposal.PullRequestDelivery delivery, CancellationToken cancellationToken) =>
        ValueTask.FromResult(Open(delivery));

    public OpenedPullRequest Open(Foundry.Domain.Proposal.PullRequestDelivery delivery)
    {
        if (!contentsWritable)
        {
            throw new ForgePermissionMissingException("contents:write");
        }

        opened.Add(delivery);
        var number = opened.Count.ToString(CultureInfo.InvariantCulture);
        var address = new Uri("https://github.com/" + delivery.Base().Repository.Value + "/pull/" + number);
        return pushed is null ? new OpenedPullRequest(address, delivery.Branch()) : new OpenedPullRequest(address, delivery.Branch(), new PullRequestPin(number, pushed));
    }
}
