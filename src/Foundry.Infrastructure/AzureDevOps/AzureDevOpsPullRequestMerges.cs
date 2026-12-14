using System.Globalization;
using System.Text.Json.Nodes;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.JsonTrees;

namespace Foundry.Infrastructure.AzureDevOps;

/// <summary>
/// Reads and completes, with Foundry's token, a pull request Foundry opened on Azure DevOps (E4.3): the Anti-Corruption
/// Layer between <see cref="IPullRequestMergesGateway"/> and the Azure DevOps REST API. A repository of another forge is
/// not reached; a token Azure DevOps refuses (401, 403, its sign-in page) is the missing right « Code (Read &amp; Write) ».
/// The pull request is read by the id Azure DevOps gave it when Foundry opened it (<c>GET …/pullrequests/{id}</c>), with
/// its head commit (<c>lastMergeSourceCommit</c>): one whose <c>targetRefName</c> is no longer the branch Foundry opened it
/// on is retargeted; <c>completed</c> is merged, with its <c>lastMergeCommit</c>; <c>abandoned</c> is closed; an active
/// one that is a draft waits; <c>mergeStatus</c> <c>conflicts</c>, <c>rejectedByPolicy</c> or <c>failure</c> is blocked;
/// <c>succeeded</c> is ready once every enabled blocking policy of the branch is <c>approved</c>
/// (<c>GET {project}/_apis/policy/evaluations</c>: builds, required reviewers, statuses), and waits otherwise. The
/// completion sends the commit Foundry pushed as <c>lastMergeSourceCommit</c>, with <c>bypassPolicy</c> false
/// (<c>PATCH …/pullrequests/{id}</c>): another head is refused by Azure DevOps (409), so is anything its policies forbid;
/// Foundry never asks to bypass them. The completion is merged only when Azure DevOps answers it <c>completed</c> with its
/// merge commit; still active, it is pending, and a later read tells whether Azure DevOps completed or abandoned it.
/// </summary>
internal sealed class AzureDevOpsPullRequestMerges(AzureDevOpsApi api) : IPullRequestMergesGateway
{
    private const string Completed = "completed";
    private const string Heads = "refs/heads/";

    private static readonly string[] Blocked = ["conflicts", "rejectedByPolicy", "failure"];

    public ForgePullRequestStatus StatusOf(PullRequestLocation pullRequest) =>
        Exchange(pullRequest, target => target.Status(pullRequest));

    public ForgeMergeResult Merge(PullRequestLocation pullRequest) =>
        Exchange(pullRequest, target => target.Complete(pullRequest));

    public async ValueTask<ForgePullRequestStatus> StatusOfAsync(PullRequestLocation pullRequest, CancellationToken cancellationToken) =>
        await ExchangeAsync(pullRequest, target => target.StatusAsync(pullRequest, cancellationToken), cancellationToken).ConfigureAwait(false);

    public async ValueTask<ForgeMergeResult> MergeAsync(PullRequestLocation pullRequest, CancellationToken cancellationToken) =>
        await ExchangeAsync(pullRequest, target => target.CompleteAsync(pullRequest, cancellationToken), cancellationToken).ConfigureAwait(false);

    private T Exchange<T>(PullRequestLocation pullRequest, Func<Target, T> exchange)
    {
        var @base = pullRequest.Branches.Base;
        var repository = AzureDevOpsRepository.Of(@base.Repository) ?? throw new ForgeRepositoryNotFoundException(@base);
        try
        {
            return exchange(TargetOf(repository, @base, api.Get(repository.Path())));
        }
        catch (AzureDevOpsUnreachableException unreachable)
        {
            throw new ForgeUnavailableException(Forge.AzureDevOps, unreachable);
        }
    }

    private async Task<T> ExchangeAsync<T>(PullRequestLocation pullRequest, Func<Target, Task<T>> exchange, CancellationToken cancellation)
    {
        var @base = pullRequest.Branches.Base;
        var repository = AzureDevOpsRepository.Of(@base.Repository) ?? throw new ForgeRepositoryNotFoundException(@base);
        try
        {
            var found = await api.GetAsync(repository.Path(), cancellation).ConfigureAwait(false);
            return await exchange(TargetOf(repository, @base, found)).ConfigureAwait(false);
        }
        catch (AzureDevOpsUnreachableException unreachable)
        {
            throw new ForgeUnavailableException(Forge.AzureDevOps, unreachable);
        }
    }

    private Target TargetOf(AzureDevOpsRepository repository, RepositoryBranch @base, AzureDevOpsAnswer found)
    {
        if (found.Is(404))
        {
            throw new ForgeRepositoryNotFoundException(@base);
        }
        var body = Accepted(found);
        return new Target(api, repository, body.Path("id").AsText(), body.Path("project").Path("id").AsText());
    }

    private static JsonTree Accepted(AzureDevOpsAnswer answer) =>
        answer.Forbidden() ? throw new ForgePermissionMissingException(AzureDevOpsPullRequests.CodeWrite) : answer.SucceededBody();

    /// <summary>The repository the pull request lives in, as Azure DevOps knows it.</summary>
    private sealed record Target(AzureDevOpsApi Api, AzureDevOpsRepository Repository, string Id, string Project)
    {
        public ForgePullRequestStatus Status(PullRequestLocation location)
        {
            var pullRequest = Accepted(Api.Get(PullRequestPath(location)));
            if (Settled(location, pullRequest) is { } settled)
            {
                return settled;
            }
            var number = pullRequest.Path("pullRequestId").AsText();
            var readiness = Verdict(pullRequest) ?? Approval(Accepted(Api.Get(PoliciesPath(number))));
            return Active(pullRequest, readiness);
        }

        public async Task<ForgePullRequestStatus> StatusAsync(PullRequestLocation location, CancellationToken cancellation)
        {
            var pullRequest = Accepted(await Api.GetAsync(PullRequestPath(location), cancellation).ConfigureAwait(false));
            if (Settled(location, pullRequest) is { } settled)
            {
                return settled;
            }
            var number = pullRequest.Path("pullRequestId").AsText();
            var readiness = Verdict(pullRequest)
                ?? Approval(Accepted(await Api.GetAsync(PoliciesPath(number), cancellation).ConfigureAwait(false)));
            return Active(pullRequest, readiness);
        }

        public ForgeMergeResult Complete(PullRequestLocation location) =>
            Completion(Api.Patch(PullRequestPath(location), CompletionBody(location)));

        public async Task<ForgeMergeResult> CompleteAsync(PullRequestLocation location, CancellationToken cancellation) =>
            Completion(await Api.PatchAsync(PullRequestPath(location), CompletionBody(location), cancellation).ConfigureAwait(false));

        private static JsonObject CompletionBody(PullRequestLocation location) => new()
        {
            ["status"] = Completed,
            ["lastMergeSourceCommit"] = new JsonObject { ["commitId"] = location.Pin().Head.Value },
            ["completionOptions"] = new JsonObject { ["bypassPolicy"] = false, ["deleteSourceBranch"] = true },
        };

        private static ForgeMergeResult Completion(AzureDevOpsAnswer completed)
        {
            if (completed.Forbidden())
            {
                throw new ForgePermissionMissingException(AzureDevOpsPullRequests.CodeWrite);
            }
            if (completed.Succeeded())
            {
                return MergeCommit(completed.Body) is { } commit
                    ? new ForgeMergeResult(ForgeMergeOutcome.Merged, commit)
                    : new ForgeMergeResult(ForgeMergeOutcome.Pending, completed.Body.Path("status").AsText("active"));
            }
            var outcome = completed.Is(409) ? ForgeMergeOutcome.Moved : ForgeMergeOutcome.Refused;
            return new ForgeMergeResult(outcome, completed.Body.Path("message").AsText(completed.Status.ToString(CultureInfo.InvariantCulture)));
        }

        private string PullRequestPath(PullRequestLocation location) => Repository.Path(Id) + "/pullrequests/" + location.Pin().Number;

        /// <summary>The status of a pull request Azure DevOps retargeted, completed or closed; none while it is active.</summary>
        private static ForgePullRequestStatus? Settled(PullRequestLocation location, JsonTree pullRequest)
        {
            var number = pullRequest.Path("pullRequestId").AsText();
            var head = pullRequest.Path("lastMergeSourceCommit").Path("commitId").AsText();
            var status = pullRequest.Path("status").AsText();
            var @base = pullRequest.Path("targetRefName").AsText();
            if (Heads + location.Branches.Base.Branch.Value != @base)
            {
                return new ForgePullRequestStatus(number, head, MergeReadiness.Retargeted,
                    @base.StartsWith(Heads, StringComparison.Ordinal) ? @base[Heads.Length..] : @base);
            }
            if (status == Completed)
            {
                return new ForgePullRequestStatus(number, head, MergeReadiness.Merged, pullRequest.Path("lastMergeCommit").Path("commitId").AsText());
            }
            return status == "active" ? null : new ForgePullRequestStatus(number, head, MergeReadiness.Closed, status);
        }

        private static ForgePullRequestStatus Active(JsonTree pullRequest, MergeReadiness readiness) =>
            new(pullRequest.Path("pullRequestId").AsText(), pullRequest.Path("lastMergeSourceCommit").Path("commitId").AsText(), readiness,
                pullRequest.Path("mergeStatus").AsText("notSet"));

        /// <summary>
        /// What an active pull request is without asking its policies: blocked, or waiting when it is a draft or not yet
        /// <c>succeeded</c>; none when only the policies can tell.
        /// </summary>
        private static MergeReadiness? Verdict(JsonTree pullRequest)
        {
            var state = pullRequest.Path("mergeStatus").AsText("notSet");
            if (Blocked.Contains(state))
            {
                return MergeReadiness.Blocked;
            }
            return pullRequest.Path("isDraft").AsBoolean(false) || state != "succeeded" ? MergeReadiness.Waiting : null;
        }

        private string PoliciesPath(string number) => Repository.PolicyEvaluations() + "?artifactId="
            + Uri.EscapeDataString("vstfs:///CodeReview/CodeReviewId/" + Project + "/" + number);

        /// <summary>Ready when every enabled blocking policy of the pull request is approved; waiting otherwise.</summary>
        private static MergeReadiness Approval(JsonTree answer) =>
            answer.Path("value").Elements()
                .Where(evaluation => evaluation.Path("configuration").Path("isEnabled").AsBoolean(false)
                    && evaluation.Path("configuration").Path("isBlocking").AsBoolean(false))
                .All(evaluation => evaluation.Path("status").AsText() == "approved")
                ? MergeReadiness.Ready
                : MergeReadiness.Waiting;

        /// <summary>The merge commit of a pull request Azure DevOps says completed.</summary>
        private static string? MergeCommit(JsonTree pullRequest)
        {
            if (pullRequest.Path("status").AsText() != Completed)
            {
                return null;
            }
            var commit = pullRequest.Path("lastMergeCommit").Path("commitId").AsText();
            return string.IsNullOrWhiteSpace(commit) ? null : commit;
        }
    }
}
