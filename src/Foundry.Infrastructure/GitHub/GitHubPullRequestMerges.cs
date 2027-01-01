using System.Globalization;
using System.Text.Json.Nodes;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Forges;
using Foundry.Toolkit.JsonTrees;

namespace Foundry.Infrastructure.GitHub;

/// <summary>
/// Reads and merges, as the GitHub App, a pull request Foundry opened (E4.3): the Anti-Corruption Layer between
/// <see cref="IPullRequestMergesGateway"/> and GitHub's pull request API. A repository of another forge, or one the App is
/// not installed on, is not reached. Every exchange holds the token of <see cref="GitHubPullRequests"/>, limited to the
/// repository with <c>contents:write</c> and <c>pull_requests:write</c>: without them, nothing is asked. The pull request
/// is read by the number GitHub gave it when Foundry opened it (<c>GET pulls/{number}</c>), with its head commit; one
/// whose base is no longer the branch Foundry opened it on is retargeted; an open one whose <c>mergeable_state</c> is
/// <c>clean</c> or <c>has_hooks</c> is ready (mergeable, every required status green), <c>dirty</c> is blocked
/// (conflicts), anything else waits (required checks running or failing, a review required, behind its base, a draft, not
/// computed yet); a closed one is merged when GitHub says so, with its merge commit, closed otherwise. The merge sends only
/// the commit Foundry pushed (<c>PUT pulls/{number}/merge</c> with <c>sha</c>): GitHub refuses it when the head is another
/// commit (409), and refuses what its protections forbid (405, 422): Foundry never asks to bypass them. Once merged, the
/// branch Foundry created is deleted, as Azure DevOps deletes it on completion; a deletion GitHub refuses leaves it. One closed
/// without being merged (<c>PATCH pulls/{number}</c>) loses its branch too, unless someone pushed to it.
/// </summary>
internal sealed class GitHubPullRequestMerges(GitHubApp app, IForgeLog log) : IPullRequestMergesGateway
{
    private static readonly string[] Writes = ["contents", "pull_requests"];
    private static readonly string[] Ready = ["clean", "has_hooks"];

    public async ValueTask<ForgePullRequestStatus> StatusOfAsync(PullRequestLocation pullRequest, CancellationToken cancellationToken) =>
        await ExchangeAsync(pullRequest, session => session.StatusAsync(pullRequest, cancellationToken), cancellationToken).ConfigureAwait(false);

    public async ValueTask<ForgeMergeResult> MergeAsync(PullRequestLocation pullRequest, CancellationToken cancellationToken) =>
        await ExchangeAsync(pullRequest, session => session.MergeAsync(pullRequest, cancellationToken), cancellationToken).ConfigureAwait(false);

    public async ValueTask<bool> CloseAsync(PullRequestLocation pullRequest, CancellationToken cancellationToken) =>
        await ExchangeAsync(pullRequest, session => session.CloseAsync(pullRequest, cancellationToken), cancellationToken).ConfigureAwait(false);

    private async Task<T> ExchangeAsync<T>(PullRequestLocation pullRequest, Func<Session, Task<T>> exchange, CancellationToken cancellation)
    {
        var @base = pullRequest.Branches.Base;
        try
        {
            Known(@base);
            var installation = Installed(@base, await app.InstallationOnAsync(@base.Repository, cancellation).ConfigureAwait(false));
            var token = await app.TokenForAsync(installation, @base.Repository, GitHubApp.WritePullRequest, cancellation).ConfigureAwait(false);
            return await exchange(new Session(app.Api, token, "/repos/" + @base.Repository.Value, log)).ConfigureAwait(false);
        }
        catch (GitHubUnreachableException unreachable)
        {
            throw new ForgeUnavailableException(Forge.GitHub, unreachable);
        }
    }

    /// <summary>Refuses a repository of another forge, before anything is asked.</summary>
    private static void Known(RepositoryBranch @base)
    {
        if (@base.Repository.Forge != Forge.GitHub)
        {
            throw new ForgeRepositoryNotFoundException(@base);
        }
    }

    /// <summary>The installation, when the App holds it with the write permissions; refused otherwise.</summary>
    private static Installation Installed(RepositoryBranch @base, Installation? installation)
    {
        var found = installation ?? throw new ForgeRepositoryNotFoundException(@base);
        return found.MissingWrite(Writes) is { } missing ? throw new ForgePermissionMissingException(missing) : found;
    }

    /// <summary>The exchanges of one question on one repository, with one token.</summary>
    private sealed record Session(GitHubApi Api, InstallationToken Token, string Repository, IForgeLog Log)
    {
        public async Task<ForgePullRequestStatus> StatusAsync(PullRequestLocation location, CancellationToken cancellation) =>
            StatusOf(location, GitHubApp.Succeeded(await Api.GetAsync(PullRequestPath(location), Token.Value, cancellation).ConfigureAwait(false)));

        public async Task<ForgeMergeResult> MergeAsync(PullRequestLocation location, CancellationToken cancellation)
        {
            var merged = await Api.PutAsync(MergePath(location), Token.Value, MergeBody(location), cancellation).ConfigureAwait(false);
            var result = MergeResult(merged);
            if (result.Outcome == ForgeMergeOutcome.Merged)
            {
                await DeleteBranchAsync(location, cancellation).ConfigureAwait(false);
            }
            return result;
        }

        /// <summary>Whether the pull request is closed without being merged; its branch then goes, when it holds only the commit Foundry pushed.</summary>
        public async Task<bool> CloseAsync(PullRequestLocation location, CancellationToken cancellation)
        {
            var pullRequest = GitHubApp.Succeeded(await Api.GetAsync(PullRequestPath(location), Token.Value, cancellation).ConfigureAwait(false));
            if (pullRequest.Path("state").AsText() == "open")
            {
                pullRequest = Closed(await Api.PatchAsync(PullRequestPath(location), Token.Value, new JsonObject { ["state"] = "closed" }, cancellation).ConfigureAwait(false));
            }

            if (pullRequest.Path("merged").AsBoolean(false))
            {
                return false;
            }

            if (await HoldsPinAsync(location, cancellation).ConfigureAwait(false))
            {
                await DeleteBranchAsync(location, cancellation).ConfigureAwait(false);
            }

            return true;
        }

        // The branch itself is read, never the head the pull request keeps: once closed, the same change may be asked again on a
        // branch of the same name.
        private async Task<bool> HoldsPinAsync(PullRequestLocation location, CancellationToken cancellation)
        {
            var branch = await Api.GetAsync(Repository + "/git/ref/heads/" + location.Branches.Head.Value, Token.Value, cancellation).ConfigureAwait(false);
            return !branch.Is(404) && GitHubApp.Succeeded(branch).Path("object").Path("sha").AsText() == location.Pin().Head.Value;
        }

        private static JsonTree Closed(GitHubAnswer closed) =>
            closed.Is(403) ? throw new ForgePermissionMissingException("pull_requests:write") : GitHubApp.Succeeded(closed);

        private string PullRequestPath(PullRequestLocation location) => Repository + "/pulls/" + location.Pin().Number;

        private string MergePath(PullRequestLocation location) => PullRequestPath(location) + "/merge";

        private static JsonObject MergeBody(PullRequestLocation location) => new() { ["sha"] = location.Pin().Head.Value };

        private static ForgePullRequestStatus StatusOf(PullRequestLocation location, JsonTree pullRequest)
        {
            var head = pullRequest.Path("head").Path("sha").AsText();
            var number = pullRequest.Path("number").AsText();
            var @base = pullRequest.Path("base").Path("ref").AsText();
            if (location.Branches.Base.Branch.Value != @base)
            {
                return new ForgePullRequestStatus(number, head, MergeReadiness.Retargeted, @base);
            }
            if (pullRequest.Path("state").AsText() != "open")
            {
                return pullRequest.Path("merged").AsBoolean(false)
                    ? new ForgePullRequestStatus(number, head, MergeReadiness.Merged, pullRequest.Path("merge_commit_sha").AsText())
                    : new ForgePullRequestStatus(number, head, MergeReadiness.Closed, "closed");
            }
            var state = pullRequest.Path("mergeable_state").AsText("unknown");
            return new ForgePullRequestStatus(number, head, Readiness(state), state);
        }

        private static ForgeMergeResult MergeResult(GitHubAnswer merged)
        {
            if (merged.Is(403))
            {
                throw new ForgePermissionMissingException("contents:write");
            }
            var outcome = merged.Status switch
            {
                200 => ForgeMergeOutcome.Merged,
                409 => ForgeMergeOutcome.Moved,
                _ => ForgeMergeOutcome.Refused,
            };
            return outcome == ForgeMergeOutcome.Merged
                ? new ForgeMergeResult(outcome, merged.Body.Path("sha").AsText())
                : new ForgeMergeResult(outcome, merged.Body.Path("message").AsText(merged.Status.ToString(CultureInfo.InvariantCulture)));
        }

        private static MergeReadiness Readiness(string state)
        {
            if (state == "dirty")
            {
                return MergeReadiness.Blocked;
            }
            return Ready.Contains(state) ? MergeReadiness.Ready : MergeReadiness.Waiting;
        }

        private string BranchPath(PullRequestLocation location) => Repository + "/git/refs/heads/" + location.Branches.Head.Value;

        private async Task DeleteBranchAsync(PullRequestLocation location, CancellationToken cancellation)
        {
            try
            {
                Left(location, await Api.DeleteAsync(BranchPath(location), Token.Value, cancellation).ConfigureAwait(false));
            }
            catch (GitHubUnreachableException)
            {
                Unanswered(location);
            }
        }

        private void Left(PullRequestLocation location, GitHubAnswer deleted)
        {
            if (!deleted.Succeeded())
            {
                Log.Info("The branch " + location.Branches.Head.Value + " stays: GitHub answered " + deleted.Status.ToString(CultureInfo.InvariantCulture));
            }
        }

        private void Unanswered(PullRequestLocation location) =>
            Log.Info("The branch " + location.Branches.Head.Value + " stays: GitHub did not answer");
    }
}
