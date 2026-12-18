using System.Text.Json.Nodes;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Forges;
using Foundry.Infrastructure.JsonTrees;

namespace Foundry.Infrastructure.GitHub;

/// <summary>
/// Opens a pull request on GitHub as the GitHub App (E1.5): the Anti-Corruption Layer between a
/// <see cref="PullRequestDelivery"/> and the Git Data API. A repository of another forge is not reached. The
/// installation's permissions are read first: without <c>contents:write</c> or <c>pull_requests:write</c>, no token is
/// asked for and nothing is written (<see cref="ForgePermissionMissingException"/>). Then, with a token limited to those
/// two permissions: the head of the base branch and its tree; for a team folder change, the file as the base holds it,
/// walked tree by tree, which must be the one the change was computed from, else nothing is written
/// (<see cref="TeamFolderOutdatedException"/>); one tree holding every file with its content, one commit whose message is
/// the pull request title, the branch, and the pull request with the frozen title and body. A pull request GitHub does not
/// open has its branch deleted, so nothing is left behind. The pull request opened from a branch is read back with a token
/// that may only read (<c>GET /repos/{owner}/{repo}/pulls?head={owner}:{branch}&amp;state=all</c>, the most recent first):
/// none on another forge, on a repository the App is not installed on, or when GitHub lists none. A pull request open from
/// the branch of a delivery is rewritten (FR-302, Q2) with the same token: found open from that branch
/// (<c>state=open</c>), none otherwise; one tree holding every file on the tree of the head of the branch, one commit on that
/// head, the branch moved to it (never forced), and the pull request given the title and body of the delivery.
/// </summary>
internal sealed class GitHubPullRequests(GitHubApp app) : IForgePullRequests
{
    private const string ContentsWrite = "contents:write";
    private const string PullRequestsWrite = "pull_requests:write";
    private const string Sha = "sha";

    private static readonly string[] Writes = ["contents", "pull_requests"];

    /// <summary>
    /// The blob a base holds at a path where it holds no file: the empty text's, so that a file a team folder change
    /// creates (E4.2) is expected absent, and a file created there since is never overwritten.
    /// </summary>
    private static readonly string Absent = BlobId.Of(string.Empty).Value;

    public async ValueTask<OpenedPullRequest> OpenAsync(PullRequestDelivery delivery, CancellationToken cancellationToken)
    {
        try
        {
            ForgeKnown(delivery);
            var installation = Installed(delivery, await app.InstallationOnAsync(delivery.Base().Repository, cancellationToken).ConfigureAwait(false));
            var token = await app.TokenForAsync(installation, delivery.Base().Repository, GitHubApp.WritePullRequest, cancellationToken).ConfigureAwait(false);
            return await new Writing(app.Api, token, delivery).OpenAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (GitHubUnreachableException unreachable)
        {
            throw new ForgeUnavailableException(Forge.GitHub, unreachable);
        }
    }

    public async ValueTask<Uri?> UpdateAsync(PullRequestDelivery delivery, CancellationToken cancellationToken)
    {
        try
        {
            ForgeKnown(delivery);
            var installation = Installed(delivery, await app.InstallationOnAsync(delivery.Base().Repository, cancellationToken).ConfigureAwait(false));
            var token = await app.TokenForAsync(installation, delivery.Base().Repository, GitHubApp.WritePullRequest, cancellationToken).ConfigureAwait(false);
            return await new Writing(app.Api, token, delivery).UpdateAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (GitHubUnreachableException unreachable)
        {
            throw new ForgeUnavailableException(Forge.GitHub, unreachable);
        }
    }

    public async ValueTask<Uri?> AddressOfAsync(RepositoryName repository, BranchName head, CancellationToken cancellationToken)
    {
        try
        {
            if (repository.Forge != Forge.GitHub
                || await app.InstallationOnAsync(repository, cancellationToken).ConfigureAwait(false) is not { } installation)
            {
                return null;
            }
            var token = await app.TokenForAsync(installation, repository, GitHubApp.ReadPullRequests, cancellationToken).ConfigureAwait(false);
            var listed = await app.Api.GetAsync(HeadPath(repository, head, "all"), token.Value, cancellationToken).ConfigureAwait(false);
            return GitHubApp.Succeeded(listed).Elements()
                .Select(pullRequest => pullRequest.Path("html_url").AsText(string.Empty))
                .Where(address => address.Length > 0)
                .Select(address => new Uri(address, UriKind.RelativeOrAbsolute))
                .FirstOrDefault();
        }
        catch (GitHubUnreachableException unreachable)
        {
            throw new ForgeUnavailableException(Forge.GitHub, unreachable);
        }
    }

    /// <summary><c>/repos/{owner}/{repo}/pulls?head={owner}:{branch}&amp;state={state}</c>.</summary>
    private static string HeadPath(RepositoryName repository, BranchName head, string state) =>
        "/repos/" + repository.Value + "/pulls?head=" + Uri.EscapeDataString(repository.Value[..repository.Value.IndexOf('/', StringComparison.Ordinal)] + ":" + head.Value)
        + "&state=" + state;

    /// <summary>Refuses a repository of another forge, before anything is asked.</summary>
    private static void ForgeKnown(PullRequestDelivery delivery)
    {
        if (delivery.Base().Repository.Forge != Forge.GitHub)
        {
            throw new ForgeRepositoryNotFoundException(delivery.Base());
        }
    }

    /// <summary>The installation, when the App holds it with the write permissions; refused otherwise.</summary>
    private static Installation Installed(PullRequestDelivery delivery, Installation? installation)
    {
        var found = installation ?? throw new ForgeRepositoryNotFoundException(delivery.Base());
        return found.MissingWrite(Writes) is { } missing ? throw new ForgePermissionMissingException(missing) : found;
    }

    /// <summary>The writes of one delivery, in order, on one repository.</summary>
    private sealed record Writing(GitHubApi Api, InstallationToken Token, PullRequestDelivery Delivery)
    {
        public async Task<OpenedPullRequest> OpenAsync(CancellationToken cancellation)
        {
            var @base = BaseCommitOf(await Api.GetAsync(BaseRefPath(), Token.Value, cancellation).ConfigureAwait(false));
            var baseTree = await BaseTreeAsync(@base, cancellation).ConfigureAwait(false);
            foreach (var file in Delivery.Expected())
            {
                await ExpectAsync(baseTree, file, cancellation).ConfigureAwait(false);
            }
            var tree = await WriteAsync("/git/trees", TreeBody(baseTree), ContentsWrite, cancellation).ConfigureAwait(false);
            var commit = (await WriteAsync("/git/commits", CommitBody(tree.Path(Sha).AsText(), @base), ContentsWrite, cancellation).ConfigureAwait(false))
                .Path(Sha).AsText();
            BranchRefused(await Api.PostAsync(Repository() + "/git/refs", Token.Value, BranchBody(commit), cancellation).ConfigureAwait(false));
            try
            {
                return Opened(await WriteAsync("/pulls", PullRequest(), PullRequestsWrite, cancellation).ConfigureAwait(false), commit);
            }
            catch (Exception)
            {
                await DeleteBranchAsync(cancellation).ConfigureAwait(false);
                throw;
            }
        }

        /// <summary>
        /// The pull request open from the branch of the delivery, rewritten: its files as one more commit on the head of the
        /// branch, the branch moved to it, its title and body those of the delivery; none when none is open from that branch.
        /// </summary>
        public async Task<Uri?> UpdateAsync(CancellationToken cancellation)
        {
            var listed = GitHubApp.Succeeded(await Api.GetAsync(HeadPath(Delivery.Base().Repository, Delivery.Branch(), "open"), Token.Value, cancellation).ConfigureAwait(false));
            if (listed.Elements().Select(pullRequest => pullRequest.Path("number").AsText(string.Empty)).FirstOrDefault(number => number.Length > 0) is not { } number)
            {
                return null;
            }

            var head = GitHubApp.Succeeded(await Api.GetAsync(Repository() + "/git/ref/heads/" + Delivery.Branch().Value, Token.Value, cancellation).ConfigureAwait(false))
                .Path("object").Path(Sha).AsText();
            var headTree = await BaseTreeAsync(head, cancellation).ConfigureAwait(false);
            var tree = await WriteAsync("/git/trees", TreeBody(headTree), ContentsWrite, cancellation).ConfigureAwait(false);
            var commit = (await WriteAsync("/git/commits", CommitBody(tree.Path(Sha).AsText(), head), ContentsWrite, cancellation).ConfigureAwait(false))
                .Path(Sha).AsText();
            RefusedWrite(await Api.PatchAsync(BranchPath(), Token.Value, new JsonObject { [Sha] = commit, ["force"] = false }, cancellation).ConfigureAwait(false), ContentsWrite);
            var rewritten = RefusedWrite(
                await Api.PatchAsync(Repository() + "/pulls/" + number, Token.Value, PullRequestText(), cancellation).ConfigureAwait(false), PullRequestsWrite);
            return new Uri(rewritten.Path("html_url").AsText(), UriKind.RelativeOrAbsolute);
        }

        private OpenedPullRequest Opened(JsonTree pullRequest, string commit) =>
            new(new Uri(pullRequest.Path("html_url").AsText(), UriKind.RelativeOrAbsolute), Delivery.Branch(),
                Pin(pullRequest.Path("number").AsText(), commit));

        /// <summary>The number GitHub gave the pull request and the commit Foundry pushed, when GitHub named both (E4.3).</summary>
        private static PullRequestPin? Pin(string number, string commit) =>
            string.IsNullOrWhiteSpace(number) || string.IsNullOrWhiteSpace(commit) ? null : new PullRequestPin(number, new MergeCommit(commit));

        private string BaseRefPath() => Repository() + "/git/ref/heads/" + Delivery.Base().Branch.Value;

        private string BaseCommitOf(GitHubAnswer head)
        {
            if (head.Is(404))
            {
                throw new ForgeRepositoryNotFoundException(Delivery.Base());
            }
            return GitHubApp.Succeeded(head).Path("object").Path(Sha).AsText();
        }

        private async Task<string> BaseTreeAsync(string commit, CancellationToken cancellation) =>
            TreeOf(await Api.GetAsync(CommitPath(commit), Token.Value, cancellation).ConfigureAwait(false));

        private string CommitPath(string commit) => Repository() + "/git/commits/" + commit;

        private static string TreeOf(GitHubAnswer answer) => GitHubApp.Succeeded(answer).Path("tree").Path(Sha).AsText();

        private async Task ExpectAsync(string baseTree, BaseFile file, CancellationToken cancellation)
        {
            string? blob = baseTree;
            foreach (var name in file.Path.Split('/'))
            {
                blob = blob is null ? null : EntryOf(await Api.GetAsync(TreePath(blob), Token.Value, cancellation).ConfigureAwait(false), name);
            }
            Matches(blob, file);
        }

        private void Matches(string? blob, BaseFile file)
        {
            if ((blob ?? Absent) != file.Blob.Value)
            {
                throw new TeamFolderOutdatedException(Delivery.Base(), file.Path);
            }
        }

        private string TreePath(string tree) => Repository() + "/git/trees/" + tree;

        /// <summary>The object named so in this tree; none when it holds no such name.</summary>
        private static string? EntryOf(GitHubAnswer answer, string name) =>
            GitHubApp.Succeeded(answer).Path("tree").Elements()
                .Where(entry => entry.Path("path").AsText() == name)
                .Select(entry => entry.Path(Sha).AsText())
                .FirstOrDefault();

        private JsonObject TreeBody(string baseTree)
        {
            var files = new JsonArray([.. Delivery.Files().Select(file => new JsonObject
            {
                ["path"] = file.Path,
                ["mode"] = "100644",
                ["type"] = "blob",
                ["content"] = file.Content,
            })]);
            return new JsonObject { ["base_tree"] = baseTree, ["tree"] = files };
        }

        private JsonObject CommitBody(string tree, string parent) => new()
        {
            ["message"] = Delivery.Description().Title.Value,
            ["tree"] = tree,
            ["parents"] = new JsonArray(parent),
        };

        private JsonObject BranchBody(string commit) =>
            new() { ["ref"] = "refs/heads/" + Delivery.Branch().Value, [Sha] = commit };

        /// <summary>
        /// Refuses a branch GitHub did not create; GitHub answers 422 both for a branch that exists already and for one the
        /// repository's rules refuse, told apart by its message.
        /// </summary>
        private void BranchRefused(GitHubAnswer created)
        {
            var message = created.Body.Path("message").AsText().ToLowerInvariant();
            if (created.Is(422) && message.Contains("already exists", StringComparison.Ordinal))
            {
                throw new PullRequestBranchExistsException(Delivery.Branch());
            }
            if (created.Is(422) && message.Contains("rule", StringComparison.Ordinal))
            {
                throw new ForgeRulesRefusedException(Delivery.Branch());
            }
            RefusedWrite(created, ContentsWrite);
        }

        private async Task DeleteBranchAsync(CancellationToken cancellation)
        {
            try
            {
                await Api.DeleteAsync(BranchPath(), Token.Value, cancellation).ConfigureAwait(false);
            }
            catch (GitHubUnreachableException)
            {
                // The branch stays; the refusal of the pull request is still told.
            }
        }

        private string BranchPath() => Repository() + "/git/refs/heads/" + Delivery.Branch().Value;

        private JsonObject PullRequestText() => new()
        {
            ["title"] = Delivery.Description().Title.Value,
            ["body"] = Delivery.Description().Body.Value,
        };

        private JsonObject PullRequest() => new()
        {
            ["title"] = Delivery.Description().Title.Value,
            ["body"] = Delivery.Description().Body.Value,
            ["head"] = Delivery.Branch().Value,
            ["base"] = Delivery.Base().Branch.Value,
        };

        private async Task<JsonTree> WriteAsync(string path, JsonNode body, string permission, CancellationToken cancellation) =>
            RefusedWrite(await Api.PostAsync(Repository() + path, Token.Value, body, cancellation).ConfigureAwait(false), permission);

        /// <summary>The body of an accepted write; a write GitHub forbids (403) names the permission it needs.</summary>
        private static JsonTree RefusedWrite(GitHubAnswer answer, string permission) =>
            answer.Is(403) ? throw new ForgePermissionMissingException(permission) : GitHubApp.Succeeded(answer);

        private string Repository() => "/repos/" + Delivery.Base().Repository.Value;
    }
}
