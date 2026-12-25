using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.JsonTrees;

namespace Foundry.Infrastructure.GitHub;

/// <summary>
/// The sandbox repository of the mocks of the partners on GitHub, as the GitHub App (FR-604). Each reading and each write holds
/// a token limited to the repository and to what it needs: <c>contents</c>, <c>pull_requests</c> and <c>checks</c> in reading;
/// <c>contents</c> and <c>pull_requests</c> in writing, and <c>workflows</c> for the pull request of the workflow alone.
/// It reads the whole tree of the default branch (<c>GET …/git/trees/{branch}?recursive=1</c>; a repository without a commit
/// answers 409, and has no file), a listing GitHub cuts being a failure, never a repository with fewer files. The pull request
/// open from the branch of the mocks is told by all it changes at its head (<c>GET …/compare/{base}...{head}</c>). It is ready
/// when the App opened it and made each of its commits, the check of the workflow succeeded on that very commit, run by GitHub
/// Actions, and GitHub says it would merge it (<c>clean</c>, <c>has_hooks</c>); one another person opened is never ready, so
/// that a person merges it; one whose head another person moved, or that is no longer on top of the default branch, is written
/// again. A proposal sends each file as a blob, then one tree on that of the default branch, one commit and the branch; a pull
/// request already open from the branch (422) takes its new title and text. The merge names the commit read, and GitHub refuses
/// it when the head moved meanwhile. Any repository of another forge is <see cref="SandboxForgeNotServedException"/>.
/// </summary>
internal sealed class GitHubSandboxRepositories(GitHubApp app) : ISandboxRepositoryForgeGateway
{
    /// <summary>What Foundry needs of the App on a sandbox repository.</summary>
    internal static readonly IReadOnlyList<KeyValuePair<string, string>> Needed =
        [new("contents", "write"), new("pull_requests", "write"), new("workflows", "write"), new("checks", "read")];

    private static readonly IReadOnlyList<KeyValuePair<string, string>> Reading = [new("contents", "read"), new("pull_requests", "read"), new("checks", "read")];

    private const string Sha = "sha";
    private const string Message = "message";
    private const string User = "user";
    private const string Head = "head";

    private static readonly string[] Mergeable = ["clean", "has_hooks"];
    private static readonly string[] OutOfDate = ["dirty", "behind"];

    public async Task RequireRightsAsync(RepositoryName repository, CancellationToken cancellationToken) =>
        await AnsweredAsync(repository, async () => await InstalledAsync(repository, Needed, cancellationToken).ConfigureAwait(false)).ConfigureAwait(false);

    public async Task<SandboxReading> ReadAsync(RepositoryName repository, BranchName workflow, CancellationToken cancellationToken) =>
        await AnsweredAsync(repository, async () =>
        {
            var session = await SessionAsync(repository, Reading, cancellationToken).ConfigureAwait(false);
            var main = await session.DefaultBranchAsync(cancellationToken).ConfigureAwait(false);
            return new SandboxReading(
                await session.FilesAsync(main, cancellationToken).ConfigureAwait(false),
                await session.MocksAsync(main, cancellationToken).ConfigureAwait(false),
                await session.LastFromAsync(workflow, cancellationToken).ConfigureAwait(false));
        }).ConfigureAwait(false);

    public async Task ProposeAsync(RepositoryName repository, SandboxPullRequest pullRequest, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(pullRequest);
        await AnsweredAsync(repository, async () =>
        {
            var rights = pullRequest.Branch == SandboxPullRequest.MocksBranch ? GitHubApp.WritePullRequest : GitHubSdkInitialisations.WriteInitialisation;
            var session = await SessionAsync(repository, rights, cancellationToken).ConfigureAwait(false);
            await session.ProposeAsync(pullRequest, cancellationToken).ConfigureAwait(false);
            return true;
        }).ConfigureAwait(false);
    }

    public async Task<bool> MergeAsync(RepositoryName repository, SandboxProposal proposal, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(proposal);
        return await AnsweredAsync(repository, async () =>
            await (await SessionAsync(repository, GitHubApp.WritePullRequest, cancellationToken).ConfigureAwait(false)).MergeAsync(proposal, cancellationToken).ConfigureAwait(false)).ConfigureAwait(false);
    }

    public async Task CloseAsync(RepositoryName repository, SandboxProposal proposal, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(proposal);
        await AnsweredAsync(repository, async () =>
        {
            var session = await SessionAsync(repository, GitHubApp.WritePullRequest, cancellationToken).ConfigureAwait(false);
            return await session.WriteAsync(session.Api.PatchAsync(session.PullRequest(proposal.Number), session.Token, new JsonObject { ["state"] = "closed" }, cancellationToken)).ConfigureAwait(false);
        }).ConfigureAwait(false);
    }

    /// <summary>The exchange, its failure told as that of the forge; a repository of another forge is refused before anything is asked.</summary>
    private static async Task<T> AnsweredAsync<T>(RepositoryName repository, Func<Task<T>> exchange)
    {
        ArgumentNullException.ThrowIfNull(repository);
        if (repository.Forge != Forge.GitHub)
        {
            throw new SandboxForgeNotServedException(repository.Forge);
        }

        try
        {
            return await exchange().ConfigureAwait(false);
        }
        catch (GitHubUnreachableException unreachable)
        {
            throw new SandboxForgeUnavailableException(repository.Forge, unreachable);
        }
    }

    /// <summary>The installation of the App on the repository, once it has these rights; every one that is missing is named.</summary>
    private async Task<Installation> InstalledAsync(RepositoryName repository, IReadOnlyList<KeyValuePair<string, string>> rights, CancellationToken cancellation)
    {
        var installation = await app.InstallationOnAsync(repository, cancellation).ConfigureAwait(false) ?? throw new SandboxRepositoryNotReachableException(repository);
        string[] missing = [.. rights.Where(right => !Grants(installation.Permissions.Path(right.Key).AsText(string.Empty), right.Value)).Select(right => right.Key + ": " + right.Value)];
        return missing.Length == 0 ? installation : throw new SandboxRightMissingException(missing);
    }

    private static bool Grants(string granted, string needed) => granted == "write" || granted == needed;

    private async Task<Session> SessionAsync(RepositoryName repository, IReadOnlyList<KeyValuePair<string, string>> rights, CancellationToken cancellation)
    {
        var installation = await InstalledAsync(repository, rights, cancellation).ConfigureAwait(false);
        var token = await app.TokenForAsync(installation, repository, rights, cancellation).ConfigureAwait(false);
        return new Session(app.Api, token.Value, repository.Value, installation.Login, rights);
    }

    /// <summary>The exchanges of one reading or one write on one repository, with one token.</summary>
    private sealed record Session(GitHubApi Api, string Token, string Repository, string Login, IReadOnlyList<KeyValuePair<string, string>> Rights)
    {
        private string Path => "/repos/" + Repository;

        internal string PullRequest(long number) => Path + "/pulls/" + number.ToString(CultureInfo.InvariantCulture);

        internal async Task<string> DefaultBranchAsync(CancellationToken cancellation) =>
            (await GetAsync(Path, cancellation).ConfigureAwait(false)).Path("default_branch").AsText();

        internal async Task<SandboxTree> FilesAsync(string branch, CancellationToken cancellation)
        {
            var answer = await Api.GetAsync(Path + "/git/trees/" + Uri.EscapeDataString(branch) + "?recursive=1", Token, cancellation).ConfigureAwait(false);
            if (answer.Is(409))
            {
                return SandboxTree.Empty;
            }

            var tree = GitHubApp.Succeeded(answer);
            return tree.Path("truncated").AsBoolean(false)
                ? throw new GitHubUnreachableException("GitHub cut the listing of the files")
                : SandboxTree.Of(tree.Path("tree").Elements().Where(entry => entry.Path("type").AsText() != "tree")
                    .Select(entry => new SandboxFile(entry.Path("path").AsText(), new BlobId(entry.Path(Sha).AsText()))));
        }

        /// <summary>The last pull request proposed from this branch, open or not; none.</summary>
        internal async Task<Uri?> LastFromAsync(BranchName branch, CancellationToken cancellation) =>
            (await FromAsync(branch, "all", cancellation).ConfigureAwait(false)).Select(AddressOf).FirstOrDefault();

        internal async Task<SandboxProposal?> MocksAsync(string main, CancellationToken cancellation)
        {
            if ((await FromAsync(SandboxPullRequest.MocksBranch, "open", cancellation).ConfigureAwait(false)).FirstOrDefault() is not { } listed)
            {
                return null;
            }

            var number = listed.Path("number").AsLong(0);
            var pullRequest = await GetAsync(PullRequest(number), cancellation).ConfigureAwait(false);
            var head = pullRequest.Path(Head).Path(Sha).AsText();
            var compared = await GetAsync(Path + "/compare/" + Uri.EscapeDataString(main) + "..." + Uri.EscapeDataString(head), cancellation).ConfigureAwait(false);
            var state = await StateOfAsync(pullRequest, main, head, compared, cancellation).ConfigureAwait(false);
            return new SandboxProposal(number, head, AddressOf(pullRequest), ChangeOf(compared), state);
        }

        internal async Task ProposeAsync(SandboxPullRequest pullRequest, CancellationToken cancellation)
        {
            var main = await DefaultBranchAsync(cancellation).ConfigureAwait(false);
            var (head, tree) = await HeadAsync(main, cancellation).ConfigureAwait(false);
            var entries = new JsonArray();
            foreach (var file in pullRequest.Written)
            {
                var blob = await WriteAsync(Api.PostAsync(Path + "/git/blobs", Token, new JsonObject { ["content"] = file.Text, ["encoding"] = "utf-8" }, cancellation)).ConfigureAwait(false);
                entries.Add((JsonNode)Entry(file.Path, blob.Path(Sha).AsText()));
            }

            foreach (var path in pullRequest.Removed)
            {
                entries.Add((JsonNode)Entry(path, null));
            }

            var written = await WriteAsync(Api.PostAsync(Path + "/git/trees", Token, new JsonObject { ["base_tree"] = tree, ["tree"] = entries }, cancellation)).ConfigureAwait(false);
            var commit = await WriteAsync(Api.PostAsync(Path + "/git/commits", Token, new JsonObject
            {
                [Message] = pullRequest.Words.Title,
                ["tree"] = written.Path(Sha).AsText(),
                ["parents"] = new JsonArray(head),
            }, cancellation)).ConfigureAwait(false);
            await MoveAsync(pullRequest.Branch, commit.Path(Sha).AsText(), cancellation).ConfigureAwait(false);
            await OpenAsync(pullRequest, main, cancellation).ConfigureAwait(false);
        }

        internal async Task<bool> MergeAsync(SandboxProposal proposal, CancellationToken cancellation)
        {
            var merged = await Api.PutAsync(PullRequest(proposal.Number) + "/merge", Token, new JsonObject { [Sha] = proposal.Head }, cancellation).ConfigureAwait(false);
            if (merged.Is(405) || merged.Is(409) || merged.Is(422))
            {
                return false;
            }

            Written(merged);
            // Left behind, the branch is moved by the next proposal.
            await Api.DeleteAsync(Path + "/git/refs/heads/" + SandboxPullRequest.MocksBranch.Value, Token, cancellation).ConfigureAwait(false);
            return true;
        }

        internal async Task<JsonTree> WriteAsync(Task<GitHubAnswer> write) => Written(await write.ConfigureAwait(false));

        /// <summary>The body of an accepted write; one GitHub forbids (403) names the rights it needs.</summary>
        private JsonTree Written(GitHubAnswer answer) =>
            answer.Is(403) ? throw new SandboxRightMissingException([.. Rights.Select(right => right.Key + ": " + right.Value)]) : GitHubApp.Succeeded(answer);

        private async Task<JsonTree> GetAsync(string path, CancellationToken cancellation) =>
            GitHubApp.Succeeded(await Api.GetAsync(path, Token, cancellation).ConfigureAwait(false));

        private async Task<List<JsonTree>> FromAsync(BranchName branch, string state, CancellationToken cancellation) =>
            [.. (await GetAsync(Path + "/pulls?head=" + Uri.EscapeDataString(Repository.Split('/')[0] + ":" + branch.Value) + "&state=" + state, cancellation).ConfigureAwait(false)).Elements()];

        private async Task<SandboxProposalState> StateOfAsync(JsonTree pullRequest, string main, string head, JsonTree compared, CancellationToken cancellation)
        {
            var mergeable = pullRequest.Path("mergeable_state").AsText("unknown");
            if (OutOfDate.Contains(mergeable) || pullRequest.Path("base").Path("ref").AsText() != main
                || !compared.Path("commits").Elements().All(commit => commit.Path("author").Path("login").AsText(string.Empty) == Login))
            {
                return SandboxProposalState.Outdated;
            }

            return Mergeable.Contains(mergeable) && pullRequest.Path(User).Path("login").AsText(string.Empty) == Login && await IsCheckedAsync(head, cancellation).ConfigureAwait(false)
                ? SandboxProposalState.Ready
                : SandboxProposalState.Waiting;
        }

        /// <summary>Whether the check of the workflow succeeded on this commit, each time it ran there.</summary>
        private async Task<bool> IsCheckedAsync(string commit, CancellationToken cancellation)
        {
            var runs = (await GetAsync(Path + "/commits/" + Uri.EscapeDataString(commit) + "/check-runs?check_name=" + SandboxWorkflow.Check + "&filter=latest", cancellation).ConfigureAwait(false))
                .Path("check_runs").Elements().Where(run => run.Path("app").Path("slug").AsText(string.Empty) == "github-actions").ToList();
            return runs.Count > 0 && runs.TrueForAll(run => run.Path("conclusion").AsText(string.Empty) == "success");
        }

        private static SandboxChange ChangeOf(JsonTree compared)
        {
            var files = compared.Path("files").Elements().ToList();
            var renamed = files.Select(file => file.Path("previous_filename").AsText(string.Empty)).Where(path => path.Length > 0);
            return new SandboxChange(
                files.Where(file => file.Path("status").AsText() != "removed").Select(file => new SandboxFile(file.Path("filename").AsText(), new BlobId(file.Path(Sha).AsText()))).ToValueList(),
                files.Where(file => file.Path("status").AsText() == "removed").Select(file => file.Path("filename").AsText()).Concat(renamed).ToValueList());
        }

        private static Uri AddressOf(JsonTree pullRequest) => new(pullRequest.Path("html_url").AsText());

        private static JsonObject Entry(string path, string? blob) => new() { ["path"] = path, ["mode"] = "100644", ["type"] = "blob", [Sha] = blob };

        /// <summary>The head commit of the default branch and its tree; a repository without a commit gets its first one, a README of one line.</summary>
        private async Task<(string Head, string Tree)> HeadAsync(string main, CancellationToken cancellation)
        {
            var head = await Api.GetAsync(Path + "/commits/" + Uri.EscapeDataString(main), Token, cancellation).ConfigureAwait(false);
            if (!head.Is(409))
            {
                var found = GitHubApp.Succeeded(head);
                return (found.Path(Sha).AsText(), found.Path("commit").Path("tree").Path(Sha).AsText());
            }

            var first = (await WriteAsync(Api.PutAsync(Path + "/contents/README.md", Token, new JsonObject
            {
                [Message] = "README",
                ["content"] = Convert.ToBase64String(Encoding.UTF8.GetBytes("# " + Repository.Split('/')[1] + "\n")),
                ["branch"] = main,
            }, cancellation)).ConfigureAwait(false)).Path("commit");
            return (first.Path(Sha).AsText(), first.Path("tree").Path(Sha).AsText());
        }

        /// <summary>The branch on this commit: created, or moved there.</summary>
        private async Task MoveAsync(BranchName branch, string commit, CancellationToken cancellation)
        {
            var created = await Api.PostAsync(Path + "/git/refs", Token, new JsonObject { ["ref"] = "refs/heads/" + branch.Value, [Sha] = commit }, cancellation).ConfigureAwait(false);
            if (created.Is(422))
            {
                await WriteAsync(Api.PatchAsync(Path + "/git/refs/heads/" + branch.Value, Token, new JsonObject { [Sha] = commit, ["force"] = true }, cancellation)).ConfigureAwait(false);
                return;
            }

            Written(created);
        }

        /// <summary>Opens the pull request, or writes the title and the text of the one another pass, or another replica, opened.</summary>
        private async Task OpenAsync(SandboxPullRequest pullRequest, string main, CancellationToken cancellation)
        {
            var words = new JsonObject { ["title"] = pullRequest.Words.Title, ["body"] = pullRequest.Words.Body };
            if ((await FromAsync(pullRequest.Branch, "open", cancellation).ConfigureAwait(false)).FirstOrDefault() is { } open)
            {
                await WriteAsync(Api.PatchAsync(PullRequest(open.Path("number").AsLong(0)), Token, words, cancellation)).ConfigureAwait(false);
                return;
            }

            words[Head] = pullRequest.Branch.Value;
            words["base"] = main;
            var opened = await Api.PostAsync(Path + "/pulls", Token, words, cancellation).ConfigureAwait(false);
            // 422: another replica opened it meanwhile, from the same branch.
            if (!opened.Is(422))
            {
                Written(opened);
            }
        }
    }
}
