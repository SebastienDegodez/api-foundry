using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;

namespace Foundry.UnitTest.DeliveredExamples;

/// <summary>
/// The forge of the delivered examples scenarios: it opens the next pull request at the address a step chose, pinned by
/// the last segment of that address and one pushed commit, and says of each pull request what a step said of its number;
/// a pull request no step names is still open (ready). It is never asked to merge.
/// </summary>
internal sealed class DeliveredExamplesForge : IPullRequestForgeGateway, IPullRequestMergesGateway
{
    public ValueTask<bool> CloseAsync(PullRequestLocation pullRequest, CancellationToken cancellationToken) => throw new NotSupportedException("It is never asked to close.");

    public static readonly MergeCommit Pushed = new("8d2f3b6c4e5a7f9b1c3d4e5f6a7b8c9d0e1f2a3b");

    private readonly Dictionary<string, MergeReadiness> readiness = [];
    private Uri? next;

    /// <summary>The address of the next pull request <see cref="Open"/> opens.</summary>
    public void Next(Uri address) => next = address;

    /// <summary>What the forge says, from now on, of the pull request of that number.</summary>
    public void Says(string number, MergeReadiness said) => readiness[number] = said;

    public ValueTask<Uri?> AddressOfAsync(Foundry.Domain.SharedKernel.RepositoryName repository, Foundry.Domain.SharedKernel.BranchName head, CancellationToken cancellationToken) =>
        ValueTask.FromResult<Uri?>(null);

    public ValueTask<OpenedPullRequest> OpenAsync(Foundry.Domain.Proposal.PullRequestDelivery delivery, CancellationToken cancellationToken) =>
        ValueTask.FromResult(Open(delivery));

    public OpenedPullRequest Open(Foundry.Domain.Proposal.PullRequestDelivery delivery)
    {
        var address = next ?? throw new InvalidOperationException("no address chosen for the next pull request");
        return new OpenedPullRequest(address, delivery.Branch(), new PullRequestPin(address.Segments[^1], Pushed));
    }

    public ValueTask<ForgePullRequestStatus> StatusOfAsync(PullRequestLocation pullRequest, CancellationToken cancellationToken) =>
        ValueTask.FromResult(StatusOf(pullRequest));

    public ForgePullRequestStatus StatusOf(PullRequestLocation pullRequest) =>
        new(pullRequest.Pin().Number, Pushed.Value, readiness.GetValueOrDefault(pullRequest.Pin().Number, MergeReadiness.Ready), "");

    public ValueTask<ForgeMergeResult> MergeAsync(PullRequestLocation pullRequest, CancellationToken cancellationToken) =>
        ValueTask.FromResult(new ForgeMergeResult(ForgeMergeOutcome.Refused, ""));

}
