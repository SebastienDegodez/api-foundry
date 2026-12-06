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
            if (delivery.Base().Repository.Forge != Forge.GitHub)
            {
                throw new ForgeRepositoryNotFoundException(delivery.Base());
            }
            var installation = app.InstallationOn(delivery.Base().Repository) ?? throw new ForgeRepositoryNotFoundException(delivery.Base());
            if (installation.MissingWrite(Writes) is { } missing)
            {
                throw new ForgePermissionMissingException(missing);
            }
            var token = app.TokenFor(installation, delivery.Base().Repository, GitHubApp.WritePullRequest);
            return new Writing(app.Api, token, delivery).Open();
        }
        catch (GitHubUnreachableException unreachable)
        {
            throw new ForgeUnavailableException(Forge.GitHub, unreachable);
        }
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
                var pullRequest = Write("/pulls", PullRequest(), PullRequestsWrite);
                return new OpenedPullRequest(new Uri(pullRequest.Path("html_url").AsText(), UriKind.RelativeOrAbsolute), Delivery.Branch(),
                    Pin(pullRequest.Path("number").AsText(), commit));
            }
            catch (Exception)
            {
                DeleteBranch();
                throw;
            }
        }

        /// <summary>The number GitHub gave the pull request and the commit Foundry pushed, when GitHub named both (E4.3).</summary>
        private static PullRequestPin? Pin(string number, string commit) =>
            string.IsNullOrWhiteSpace(number) || string.IsNullOrWhiteSpace(commit) ? null : new PullRequestPin(number, new MergeCommit(commit));

        private string BaseCommit()
        {
            var head = Api.Get(Repository() + "/git/ref/heads/" + Delivery.Base().Branch.Value, Token.Value);
            if (head.Is(404))
            {
                throw new ForgeRepositoryNotFoundException(Delivery.Base());
            }
            return GitHubApp.Succeeded(head).Path("object").Path(Sha).AsText();
        }

        private string BaseTree(string commit) =>
            GitHubApp.Succeeded(Api.Get(Repository() + "/git/commits/" + commit, Token.Value)).Path("tree").Path(Sha).AsText();

        /// <summary>
        /// Refuses, before any write, a base whose tree does not hold this file with this content: the change was computed
        /// from a copy the base has moved away from.
        /// </summary>
        private void Expect(string baseTree, BaseFile file)
        {
            string? blob = baseTree;
            foreach (var name in file.Path.Split('/'))
            {
                blob = blob is null ? null : Entry(blob, name);
            }
            if ((blob ?? Absent) != file.Blob.Value)
            {
                throw new TeamFolderOutdatedException(Delivery.Base(), file.Path);
            }
        }

        /// <summary>The object named so in this tree; none when it holds no such name.</summary>
        private string? Entry(string tree, string name) =>
            GitHubApp.Succeeded(Api.Get(Repository() + "/git/trees/" + tree, Token.Value)).Path("tree").Elements()
                .Where(entry => entry.Path("path").AsText() == name)
                .Select(entry => entry.Path(Sha).AsText())
                .FirstOrDefault();

        private string Tree(string baseTree)
        {
            var files = new JsonArray([.. Delivery.Files().Select(file => new JsonObject
            {
                ["path"] = file.Path,
                ["mode"] = "100644",
                ["type"] = "blob",
                ["content"] = file.Content,
            })]);
            var tree = new JsonObject { ["base_tree"] = baseTree, ["tree"] = files };
            return Write("/git/trees", tree, ContentsWrite).Path(Sha).AsText();
        }

        private string Commit(string tree, string parent)
        {
            var commit = new JsonObject
            {
                ["message"] = Delivery.Description().Title.Value,
                ["tree"] = tree,
                ["parents"] = new JsonArray(parent),
            };
            return Write("/git/commits", commit, ContentsWrite).Path(Sha).AsText();
        }

        /// <summary>
        /// Creates the branch; GitHub answers 422 both for a branch that exists already and for one the repository's rules
        /// refuse, told apart by its message.
        /// </summary>
        private void Branch(string commit)
        {
            var created = Api.Post(Repository() + "/git/refs", Token.Value,
                new JsonObject { ["ref"] = "refs/heads/" + Delivery.Branch().Value, [Sha] = commit });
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
                Api.Delete(Repository() + "/git/refs/heads/" + Delivery.Branch().Value, Token.Value);
            }
            catch (GitHubUnreachableException)
            {
                // The branch stays; the refusal of the pull request is still told.
            }
        }

        private JsonObject PullRequest() => new()
        {
            ["title"] = Delivery.Description().Title.Value,
            ["body"] = Delivery.Description().Body.Value,
            ["head"] = Delivery.Branch().Value,
            ["base"] = Delivery.Base().Branch.Value,
        };

        private JsonTree Write(string path, JsonNode body, string permission) =>
            RefusedWrite(Api.Post(Repository() + path, Token.Value, body), permission);

        /// <summary>The body of an accepted write; a write GitHub forbids (403) names the permission it needs.</summary>
        private static JsonTree RefusedWrite(GitHubAnswer answer, string permission) =>
            answer.Is(403) ? throw new ForgePermissionMissingException(permission) : GitHubApp.Succeeded(answer);

        private string Repository() => "/repos/" + Delivery.Base().Repository.Value;
    }
}
