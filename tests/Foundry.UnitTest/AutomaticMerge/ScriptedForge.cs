using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;

namespace Foundry.UnitTest.AutomaticMerge;

/// <summary>
/// Double of the forge gateways for automatic-merge.feature: it opens every pull request as #42 of payments/order-api at
/// the commit a1b2c3d Foundry pushed, answers the status the scenario scripts (#42 unless it scripts another number), runs
/// what the scenario does while the status is read, and merges into 9f8e7d6 unless the scenario scripts a moved head or a
/// refusal. The GitHub and Azure DevOps adapters are proven against Microcks with the forge adapters.
/// </summary>
internal sealed class ScriptedForge : IPullRequestForgeGateway, IPullRequestMergesGateway
{
    public ValueTask<bool> CloseAsync(PullRequestLocation pullRequest, CancellationToken cancellationToken) => throw new NotSupportedException("It is never asked to close.");

    public const string Pushed = "a1b2c3d";
    public static readonly Uri Address = new("https://github.com/payments/order-api/pull/42");
    private const string Number = "42";
    private const string MergeCommitValue = "9f8e7d6";

    private readonly List<string> mergedHeads = [];
    private ForgePullRequestStatus status = new(Number, Pushed, MergeReadiness.Closed, "no pull request");
    private ForgeMergeResult? nextMerge;
    private Func<Task> whileRead = () => Task.CompletedTask;

    public IReadOnlyList<string> MergedHeads => mergedHeads;

    public int StatusReads { get; private set; }

    public void Reports(MergeReadiness readiness, string head, string words) => Reports(Number, readiness, head, words);

    public void Reports(string number, MergeReadiness readiness, string head, string words) =>
        status = new ForgePullRequestStatus(number, head, readiness, words);

    public void AnswersNextMerge(ForgeMergeOutcome outcome, string words) => nextMerge = new ForgeMergeResult(outcome, words);

    /// <summary>What happens, once, while Foundry reads the status.</summary>
    public void WhileTheStatusIsRead(Func<Task> happening) => whileRead = happening;

    public ValueTask<Uri?> AddressOfAsync(Foundry.Domain.SharedKernel.RepositoryName repository, Foundry.Domain.SharedKernel.BranchName head, CancellationToken cancellationToken) =>
        ValueTask.FromResult<Uri?>(null);

    public ValueTask<OpenedPullRequest> OpenAsync(Foundry.Domain.Proposal.PullRequestDelivery delivery, CancellationToken cancellationToken) =>
        ValueTask.FromResult(new OpenedPullRequest(Address, delivery.Branch(), new PullRequestPin(Number, new MergeCommit(Pushed))));

    public async ValueTask<ForgePullRequestStatus> StatusOfAsync(PullRequestLocation pullRequest, CancellationToken cancellationToken)
    {
        StatusReads++;
        Func<Task> happening = whileRead;
        whileRead = () => Task.CompletedTask;
        await happening();
        return status;
    }

    public ForgePullRequestStatus StatusOf(PullRequestLocation pullRequest)
    {
        StatusReads++;
        return status;
    }

    public ValueTask<ForgeMergeResult> MergeAsync(PullRequestLocation pullRequest, CancellationToken cancellationToken) =>
        ValueTask.FromResult(Merge(pullRequest));

    public ForgeMergeResult Merge(PullRequestLocation pullRequest)
    {
        ForgeMergeResult result = nextMerge ?? new ForgeMergeResult(ForgeMergeOutcome.Merged, MergeCommitValue);
        nextMerge = null;
        if (result.Outcome == ForgeMergeOutcome.Merged)
        {
            mergedHeads.Add(pullRequest.Pin().Head.Value);
            status = new ForgePullRequestStatus(status.Number, status.Head, MergeReadiness.Merged, result.Words);
        }

        return result;
    }
}
