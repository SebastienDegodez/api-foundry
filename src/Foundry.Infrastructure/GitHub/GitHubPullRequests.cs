using System.Text.Json.Nodes;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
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
/// open has its branch deleted, so nothing is left behind.
/// </summary>
internal sealed class GitHubPullRequests(GitHubApp app) : IPullRequestForgeGateway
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

    public OpenedPullRequest Open(PullRequestDelivery delivery)
    {
        try
        {
            ForgeKnown(delivery);
            var installation = Installed(delivery, app.InstallationOn(delivery.Base().Repository));
            var token = app.TokenFor(installation, delivery.Base().Repository, GitHubApp.WritePullRequest);
            return new Writing(app.Api, token, delivery).Open();
        }
        catch (GitHubUnreachableException unreachable)
        {
            throw new ForgeUnavailableException(Forge.GitHub, unreachable);
        }
    }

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
        public OpenedPullRequest Open()
        {
            var @base = BaseCommit();
            var baseTree = BaseTree(@base);
            foreach (var file in Delivery.Expected())
            {
                Expect(baseTree, file);
            }
            var commit = Commit(Tree(baseTree), @base);
            Branch(commit);
            try
            {
                return Opened(Write("/pulls", PullRequest(), PullRequestsWrite), commit);
            }
            catch (Exception)
            {
                DeleteBranch();
                throw;
            }
        }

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

        private OpenedPullRequest Opened(JsonTree pullRequest, string commit) =>
            new(new Uri(pullRequest.Path("html_url").AsText(), UriKind.RelativeOrAbsolute), Delivery.Branch(),
                Pin(pullRequest.Path("number").AsText(), commit));

        /// <summary>The number GitHub gave the pull request and the commit Foundry pushed, when GitHub named both (E4.3).</summary>
        private static PullRequestPin? Pin(string number, string commit) =>
            string.IsNullOrWhiteSpace(number) || string.IsNullOrWhiteSpace(commit) ? null : new PullRequestPin(number, new MergeCommit(commit));

        private string BaseRefPath() => Repository() + "/git/ref/heads/" + Delivery.Base().Branch.Value;

        private string BaseCommit() => BaseCommitOf(Api.Get(BaseRefPath(), Token.Value));

        private string BaseCommitOf(GitHubAnswer head)
        {
            if (head.Is(404))
            {
                throw new ForgeRepositoryNotFoundException(Delivery.Base());
            }
            return GitHubApp.Succeeded(head).Path("object").Path(Sha).AsText();
        }

        private string BaseTree(string commit) => TreeOf(Api.Get(CommitPath(commit), Token.Value));

        private async Task<string> BaseTreeAsync(string commit, CancellationToken cancellation) =>
            TreeOf(await Api.GetAsync(CommitPath(commit), Token.Value, cancellation).ConfigureAwait(false));

        private string CommitPath(string commit) => Repository() + "/git/commits/" + commit;

        private static string TreeOf(GitHubAnswer answer) => GitHubApp.Succeeded(answer).Path("tree").Path(Sha).AsText();

        /// <summary>
        /// Refuses, before any write, a base whose tree does not hold this file with this content: the change was computed
        /// from a copy the base has moved away from.
        /// </summary>
        private void Expect(string baseTree, BaseFile file)
        {
            string? blob = baseTree;
            foreach (var name in file.Path.Split('/'))
            {
                blob = blob is null ? null : EntryOf(Api.Get(TreePath(blob), Token.Value), name);
            }
            Matches(blob, file);
        }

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

        private string Tree(string baseTree) => Write("/git/trees", TreeBody(baseTree), ContentsWrite).Path(Sha).AsText();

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

        private string Commit(string tree, string parent) => Write("/git/commits", CommitBody(tree, parent), ContentsWrite).Path(Sha).AsText();

        private JsonObject CommitBody(string tree, string parent) => new()
        {
            ["message"] = Delivery.Description().Title.Value,
            ["tree"] = tree,
            ["parents"] = new JsonArray(parent),
        };

        private void Branch(string commit) =>
            BranchRefused(Api.Post(Repository() + "/git/refs", Token.Value, BranchBody(commit)));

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

        /// <summary>Best effort: the refusal of the pull request is what the person is told.</summary>
        private void DeleteBranch()
        {
            try
            {
                Api.Delete(BranchPath(), Token.Value);
            }
            catch (GitHubUnreachableException)
            {
                // The branch stays; the refusal of the pull request is still told.
            }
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

        private JsonObject PullRequest() => new()
        {
            ["title"] = Delivery.Description().Title.Value,
            ["body"] = Delivery.Description().Body.Value,
            ["head"] = Delivery.Branch().Value,
            ["base"] = Delivery.Base().Branch.Value,
        };

        private JsonTree Write(string path, JsonNode body, string permission) =>
            RefusedWrite(Api.Post(Repository() + path, Token.Value, body), permission);

        private async Task<JsonTree> WriteAsync(string path, JsonNode body, string permission, CancellationToken cancellation) =>
            RefusedWrite(await Api.PostAsync(Repository() + path, Token.Value, body, cancellation).ConfigureAwait(false), permission);

        /// <summary>The body of an accepted write; a write GitHub forbids (403) names the permission it needs.</summary>
        private static JsonTree RefusedWrite(GitHubAnswer answer, string permission) =>
            answer.Is(403) ? throw new ForgePermissionMissingException(permission) : GitHubApp.Succeeded(answer);

        private string Repository() => "/repos/" + Delivery.Base().Repository.Value;
    }
}
