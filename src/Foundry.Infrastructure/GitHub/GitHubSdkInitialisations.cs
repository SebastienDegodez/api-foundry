using System.Text;
using System.Text.Json.Nodes;
using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Forges;
using Foundry.Infrastructure.JsonTrees;

namespace Foundry.Infrastructure.GitHub;

/// <summary>
/// The initialisation of an SDK repository on GitHub, as the GitHub App (EP-007). It reads a repository with one token limited
/// to it and to <c>contents: read</c> and <c>pull_requests: read</c>: a file of its default branch, found in the listing of its
/// folder (<c>GET /repos/{owner}/{repo}/contents/{folder}</c>; none when GitHub answers 404, an empty repository included) then
/// read as its blob (<c>GET …/git/blobs/{sha}</c>, base64), and, when it holds none, the pull request open from a branch
/// (<c>GET …/pulls?head={owner}:{branch}&amp;state=open</c>); when it holds one, the pull request open from the branch of the
/// regeneration, with the same file read on that branch (<c>?ref={branch}</c>); nothing where the App is not installed. It opens the pull request
/// with a token limited to <c>contents</c>, <c>pull_requests</c> and <c>workflows</c> in writing, the last for the CI the pull
/// request writes in <c>.github/workflows/</c>: the default branch (<c>GET /repos/{owner}/{repo}</c>) and its head
/// (<c>GET …/commits/{branch}</c>); a repository without a commit (409) first gets a README of one line on its default branch
/// (<c>PUT …/contents/README.md</c>), which the pull request then rewrites; one tree of every file on the tree of that head, one
/// commit titled as the pull request, the branch of the initialisation on it, and the pull request onto the default branch.
/// A branch that already exists (422) is read again: open in a pull request, another click opened it meanwhile and nothing
/// more is written; left from a pull request closed without a merge, it is moved onto the new commit. A pull request GitHub
/// refuses because one is already open from the branch is left as it is. A write GitHub forbids (403) is
/// <see cref="SdkRepositoryRightMissingException"/>; a repository the App is not installed on,
/// <see cref="SdkRepositoryNotReachableException"/>; any other answer, or none, <see cref="SdkRepositoryForgeUnavailableException"/>.
/// </summary>
internal sealed class GitHubSdkInitialisations(GitHubApp app) : ISdkRepositoryForge
{
    private const string Message = "message";

    /// <summary>What opening the pull request of an initialisation needs: its files, its CI and its pull request.</summary>
    public static readonly IReadOnlyList<KeyValuePair<string, string>> WriteInitialisation =
        [new("contents", "write"), new("pull_requests", "write"), new("workflows", "write")];

    private const string Sha = "sha";
    private const int EmptyRepository = 409;
    private const int Unprocessable = 422;

    public async Task<SdkRepositoryReading?> ReadAsync(RepositoryName repository, string manifest, SdkBranches branches, CancellationToken cancellationToken) =>
        await ReadAsync(repository, GitHubApp.ReadPullRequests, async token =>
            await FileAsync(app.Api, token, repository, manifest, null, cancellationToken).ConfigureAwait(false) is { } text
                ? new SdkRepositoryReading(text, null, await RegenerationAsync(token, repository, manifest, branches.Regeneration, cancellationToken).ConfigureAwait(false))
                : new SdkRepositoryReading(null, await OpenFromAsync(app.Api, token, repository, branches.Initialisation, cancellationToken).ConfigureAwait(false)),
            cancellationToken).ConfigureAwait(false);

    private async Task<SdkRegenerationReading?> RegenerationAsync(string token, RepositoryName repository, string manifest, BranchName branch, CancellationToken cancellationToken) =>
        await OpenFromAsync(app.Api, token, repository, branch, cancellationToken).ConfigureAwait(false) is { } open
            ? new SdkRegenerationReading(open, await FileAsync(app.Api, token, repository, manifest, branch, cancellationToken).ConfigureAwait(false))
            : null;

    public async Task OpenAsync(RepositoryName repository, SdkPullRequest pullRequest, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(repository);
        ArgumentNullException.ThrowIfNull(pullRequest);
        try
        {
            var installation = await app.InstallationOnAsync(repository, cancellationToken).ConfigureAwait(false)
                ?? throw new SdkRepositoryNotReachableException(repository);
            var token = await app.TokenForAsync(installation, repository, WriteInitialisation, cancellationToken).ConfigureAwait(false);
            await new Writing(app.Api, token.Value, repository, pullRequest).OpenAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (GitHubUnreachableException unreachable)
        {
            throw new SdkRepositoryForgeUnavailableException(Forge.GitHub, unreachable);
        }
    }

    /// <summary>The text of a file of this branch, the default one when none is named; none when GitHub answers 404 for its folder, or the folder holds no such file.</summary>
    private static async Task<string?> FileAsync(GitHubApi api, string token, RepositoryName repository, string path, BranchName? branch, CancellationToken cancellationToken)
    {
        var slash = path.LastIndexOf('/');
        var at = branch is null ? string.Empty : "?ref=" + Uri.EscapeDataString(branch.Value);
        var listed = await api.GetAsync(RepositoryPath(repository) + "/contents/" + Escaped(slash < 0 ? string.Empty : path[..slash]) + at, token, cancellationToken)
            .ConfigureAwait(false);
        if (listed.Is(404))
        {
            return null;
        }

        var name = path[(slash + 1)..];
        var blob = GitHubApp.Succeeded(listed).Elements()
            .FirstOrDefault(entry => entry.Path("type").AsText(string.Empty) == "file" && entry.Path("name").AsText(string.Empty) == name);
        if (blob is null)
        {
            return null;
        }

        var content = GitHubApp.Succeeded(await api.GetAsync(RepositoryPath(repository) + "/git/blobs/" + Uri.EscapeDataString(blob.Path(Sha).AsText()), token, cancellationToken)
            .ConfigureAwait(false));
        return Encoding.UTF8.GetString(Convert.FromBase64String(content.Path("content").AsText()));
    }

    /// <summary>The address of the pull request open from this branch; none.</summary>
    private static async Task<Uri?> OpenFromAsync(GitHubApi api, string token, RepositoryName repository, BranchName branch, CancellationToken cancellationToken)
    {
        var owner = repository.Value[..repository.Value.IndexOf('/', StringComparison.Ordinal)];
        var listed = await api.GetAsync(RepositoryPath(repository) + "/pulls?head=" + Uri.EscapeDataString(owner + ":" + branch.Value) + "&state=open", token, cancellationToken)
            .ConfigureAwait(false);
        return GitHubApp.Succeeded(listed).Elements()
            .Select(pullRequest => pullRequest.Path("html_url").AsText(string.Empty))
            .Where(address => Uri.IsWellFormedUriString(address, UriKind.Absolute))
            .Select(address => new Uri(address))
            .FirstOrDefault();
    }

    /// <summary>A read of a repository the App is installed on, with a token limited to it; none where the App is not installed.</summary>
    private async Task<T?> ReadAsync<T>(
        RepositoryName repository, IReadOnlyList<KeyValuePair<string, string>> permissions, Func<string, Task<T?>> read, CancellationToken cancellationToken)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(repository);
        try
        {
            if (await app.InstallationOnAsync(repository, cancellationToken).ConfigureAwait(false) is not { } installation)
            {
                return null;
            }

            var token = await app.TokenForAsync(installation, repository, permissions, cancellationToken).ConfigureAwait(false);
            return await read(token.Value).ConfigureAwait(false);
        }
        catch (GitHubUnreachableException unreachable)
        {
            throw new SdkRepositoryForgeUnavailableException(Forge.GitHub, unreachable);
        }
    }

    private static string RepositoryPath(RepositoryName repository) => "/repos/" + repository.Value;

    private static string Escaped(string folder) => string.Join('/', folder.Split('/').Select(Uri.EscapeDataString));

    /// <summary>The writes of one initialisation, in order, on one repository.</summary>
    private sealed record Writing(GitHubApi Api, string Token, RepositoryName Repository, SdkPullRequest PullRequest)
    {
        private string Path => RepositoryPath(Repository);

        public async Task OpenAsync(CancellationToken cancellation)
        {
            var main = GitHubApp.Succeeded(await Api.GetAsync(Path, Token, cancellation).ConfigureAwait(false)).Path("default_branch").AsText();
            var (head, tree) = await HeadAsync(main, cancellation).ConfigureAwait(false);
            var written = await WriteAsync(Api.PostAsync(Path + "/git/trees", Token, TreeBody(tree), cancellation)).ConfigureAwait(false);
            var commit = (await WriteAsync(Api.PostAsync(Path + "/git/commits", Token, new JsonObject
            {
                [Message] = PullRequest.Title,
                ["tree"] = written.Path(Sha).AsText(),
                ["parents"] = new JsonArray(head),
            }, cancellation)).ConfigureAwait(false)).Path(Sha).AsText();
            if (!await BranchAsync(commit, cancellation).ConfigureAwait(false))
            {
                return;
            }

            var opened = await Api.PostAsync(Path + "/pulls", Token, new JsonObject
            {
                ["title"] = PullRequest.Title,
                ["body"] = PullRequest.Body,
                ["head"] = PullRequest.Branch.Value,
                ["base"] = main,
            }, cancellation).ConfigureAwait(false);
            if (!AlreadyExists(opened))
            {
                Refused(opened);
            }
        }

        /// <summary>The head commit of the default branch and its tree; a repository without a commit gets its first one.</summary>
        private async Task<(string Head, string Tree)> HeadAsync(string main, CancellationToken cancellation)
        {
            var head = await Api.GetAsync(Path + "/commits/" + Uri.EscapeDataString(main), Token, cancellation).ConfigureAwait(false);
            if (!head.Is(EmptyRepository))
            {
                var found = GitHubApp.Succeeded(head);
                return (found.Path(Sha).AsText(), found.Path("commit").Path("tree").Path(Sha).AsText());
            }

            var first = (await WriteAsync(Api.PutAsync(Path + "/contents/README.md", Token, new JsonObject
            {
                [Message] = PullRequest.Title,
                ["content"] = Convert.ToBase64String(Encoding.UTF8.GetBytes("# " + Repository.Value[(Repository.Value.IndexOf('/', StringComparison.Ordinal) + 1)..] + "\n")),
                ["branch"] = main,
            }, cancellation)).ConfigureAwait(false)).Path("commit");
            return (first.Path(Sha).AsText(), first.Path("tree").Path(Sha).AsText());
        }

        /// <summary>
        /// The branch of the initialisation on the commit: created, or moved there when it is left from a pull request closed
        /// without a merge; false when it is open in a pull request, which another click opened meanwhile: nothing more is written.
        /// </summary>
        private async Task<bool> BranchAsync(string commit, CancellationToken cancellation)
        {
            var created = await Api.PostAsync(Path + "/git/refs", Token, new JsonObject { ["ref"] = "refs/heads/" + PullRequest.Branch.Value, [Sha] = commit }, cancellation)
                .ConfigureAwait(false);
            if (!AlreadyExists(created))
            {
                Refused(created);
                return true;
            }

            if (await OpenFromAsync(Api, Token, Repository, PullRequest.Branch, cancellation).ConfigureAwait(false) is not null)
            {
                return false;
            }

            await WriteAsync(Api.PatchAsync(Path + "/git/refs/heads/" + PullRequest.Branch.Value, Token, new JsonObject { [Sha] = commit, ["force"] = true }, cancellation))
                .ConfigureAwait(false);
            return true;
        }

        private JsonObject TreeBody(string tree) => new()
        {
            ["base_tree"] = tree,
            ["tree"] = new JsonArray([.. PullRequest.Files.Select(file => (JsonNode)new JsonObject
            {
                ["path"] = file.Path,
                ["mode"] = "100644",
                ["type"] = "blob",
                ["content"] = file.Content,
            })]),
        };

        /// <summary>GitHub's refusal of a branch or a pull request that already exists (422, « already exists »).</summary>
        private static bool AlreadyExists(GitHubAnswer answer) =>
            answer.Is(Unprocessable) && (answer.Body.Path(Message).AsText(string.Empty) + " " + answer.Body.Path("errors").Elements().Select(error => error.Path(Message).AsText(string.Empty)).FirstOrDefault())
                .Contains("already exists", StringComparison.OrdinalIgnoreCase);

        private static async Task<JsonTree> WriteAsync(Task<GitHubAnswer> write) => Refused(await write.ConfigureAwait(false));

        /// <summary>The body of an accepted write; a write GitHub forbids (403) names the rights it needs.</summary>
        private static JsonTree Refused(GitHubAnswer answer) =>
            answer.Is(403) ? throw new SdkRepositoryRightMissingException([.. WriteInitialisation.Select(right => right.Key + ": write")]) : GitHubApp.Succeeded(answer);
    }
}
