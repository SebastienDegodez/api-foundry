using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Forges;
using Foundry.Infrastructure.JsonTrees;

namespace Foundry.Infrastructure.GitHub;

/// <summary>
/// The sandbox repository of the mocks of the partners on GitHub, as the GitHub App (FR-604). Each reading and each write holds
/// a token limited to the repository and to what it needs: <c>contents</c>, <c>pull_requests</c> and <c>checks</c> in reading;
/// <c>contents</c> and <c>pull_requests</c> in writing, and <c>workflows</c> for the pull request of the workflow alone.
/// It reads the whole tree of the default branch (<c>GET …/git/trees/{branch}?recursive=1</c>; a repository without a commit
/// answers 409, and has no file), a listing GitHub cuts being a failure, never a repository with fewer files. The pull requests
/// open from the branches of the mocks, a fork left out, are each told by all it changes at its head
/// (<c>GET …/compare/{base}...{head}</c>). One is ready when the App made each of its commits, whoever opened it, the check of
/// the workflow succeeded on that very commit, run by GitHub Actions, and GitHub says it would merge it (<c>clean</c>,
/// <c>has_hooks</c>); it is held when the rules of the repository ask for more; one whose head another person moved, a draft, or
/// one no longer on top of the default branch, is written again. A proposal sends one tree on that of the default branch, its
/// files within it (the largest each as a blob before), one commit and the branch; a pull request already open from the branch
/// takes its new title and text. The merge names the commit read, and GitHub refuses it when the head moved meanwhile; one it
/// keeps refusing at the same head is told once in the log (<see cref="RefusedMerges"/>). Any repository of another forge is
/// <see cref="SandboxForgeNotServedException"/>.
/// </summary>
internal sealed class GitHubSandboxRepositories(GitHubApp app, IForgeLog log) : ISandboxRepositoryForgeGateway
{
    /// <summary>What Foundry needs of the App on a sandbox repository.</summary>
    internal static readonly IReadOnlyList<KeyValuePair<string, string>> Needed =
        [new("contents", Write), new("pull_requests", Write), new("workflows", Write), new("checks", "read")];

    private static readonly IReadOnlyList<KeyValuePair<string, string>> Reading = [new("contents", "read"), new("pull_requests", "read"), new("checks", "read")];

    private const string Write = "write";
    private const string Sha = "sha";
    private const string Message = "message";
    private const string Head = "head";
    private const string Base = "base";
    private const string Number = "number";
    private const string FullName = "full_name";

    /// <summary>How much text one tree carries itself: past it, a file is sent apart, before.</summary>
    private const int MostTreeText = 1_000_000;

    private const int PageSize = 100;

    private static readonly string[] Mergeable = ["clean", "has_hooks"];
    private static readonly string[] OutOfDate = ["dirty", "behind", "draft"];
    private static readonly string[] AskingForMore = ["blocked", "unstable"];

    private readonly RefusedMerges refusals = new(log);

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
            var rights = SandboxPullRequest.IsOfMocks(pullRequest.Branch) ? GitHubApp.WritePullRequest : GitHubSdkInitialisations.WriteInitialisation;
            var session = await SessionAsync(repository, rights, cancellationToken).ConfigureAwait(false);
            await session.ProposeAsync(pullRequest, cancellationToken).ConfigureAwait(false);
            return true;
        }).ConfigureAwait(false);
    }

    public async Task MergeAsync(RepositoryName repository, SandboxProposal proposal, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(proposal);
        var refusal = await AnsweredAsync(repository, async () =>
            await (await SessionAsync(repository, GitHubApp.WritePullRequest, cancellationToken).ConfigureAwait(false)).MergeAsync(proposal, cancellationToken).ConfigureAwait(false)).ConfigureAwait(false);
        if (refusal is null)
        {
            refusals.Forget(proposal);
            return;
        }

        refusals.Tell(proposal, refusal);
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

    private static bool Grants(string granted, string needed) => granted == Write || granted == needed;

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

        /// <summary>The pull requests open onto the default branch from the branches of the mocks of this repository.</summary>
        internal async Task<IReadOnlyList<SandboxProposal>> MocksAsync(string main, CancellationToken cancellation)
        {
            var proposals = new List<SandboxProposal>();
            foreach (var listed in (await EveryOpenAsync(cancellation).ConfigureAwait(false)).Where(listed => IsOfMocks(listed, main)))
            {
                proposals.Add(await ProposalAsync(listed.Path(Number).AsLong(0), main, cancellation).ConfigureAwait(false));
            }

            return proposals;
        }

        private static bool IsOfMocks(JsonTree listed, string main) =>
            listed.Path(Base).Path("ref").AsText() == main && IsOfTheRepository(listed) && SandboxPullRequest.IsOfMocks(listed.Path(Head).Path("ref").AsText());

        /// <summary>Whether its branch is of the repository itself: one of a fork is another person's.</summary>
        private static bool IsOfTheRepository(JsonTree listed) =>
            listed.Path(Head).Path("repo").Path(FullName).AsText(string.Empty) == listed.Path(Base).Path("repo").Path(FullName).AsText();

        private async Task<List<JsonTree>> EveryOpenAsync(CancellationToken cancellation)
        {
            var open = new List<JsonTree>();
            var page = 0;
            List<JsonTree> listed;
            do
            {
                page++;
                listed = (await GetAsync(Path + "/pulls?state=open&per_page=" + PageSize.ToString(CultureInfo.InvariantCulture) + "&page=" + page.ToString(CultureInfo.InvariantCulture), cancellation)
                    .ConfigureAwait(false)).Elements().ToList();
                open.AddRange(listed);
            }
            while (listed.Count >= PageSize);

            return open;
        }

        private async Task<SandboxProposal> ProposalAsync(long number, string main, CancellationToken cancellation)
        {
            var pullRequest = await GetAsync(PullRequest(number), cancellation).ConfigureAwait(false);
            var head = pullRequest.Path(Head).Path(Sha).AsText();
            var compared = await GetAsync(Path + "/compare/" + Uri.EscapeDataString(main) + "..." + Uri.EscapeDataString(head), cancellation).ConfigureAwait(false);
            var check = await CheckAsync(head, cancellation).ConfigureAwait(false);
            return new SandboxProposal(new BranchName(pullRequest.Path(Head).Path("ref").AsText()), number, head, AddressOf(pullRequest), ChangeOf(compared), StateOf(pullRequest, main, compared, check))
            {
                CheckedAt = check.At,
            };
        }

        internal async Task ProposeAsync(SandboxPullRequest pullRequest, CancellationToken cancellation)
        {
            var main = await DefaultBranchAsync(cancellation).ConfigureAwait(false);
            var (head, tree) = await HeadAsync(main, cancellation).ConfigureAwait(false);
            var entries = new JsonArray();
            var carried = 0;
            foreach (var file in pullRequest.Written)
            {
                if (carried + file.Text.Length <= MostTreeText)
                {
                    carried += file.Text.Length;
                    entries.Add((JsonNode)Entry(file.Path, "content", file.Text));
                    continue;
                }

                var blob = await WriteAsync(Api.PostAsync(Path + "/git/blobs", Token, new JsonObject { ["content"] = file.Text, ["encoding"] = "utf-8" }, cancellation)).ConfigureAwait(false);
                entries.Add((JsonNode)Entry(file.Path, Sha, blob.Path(Sha).AsText()));
            }

            foreach (var path in pullRequest.Removed)
            {
                entries.Add((JsonNode)Entry(path, Sha, null));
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

        /// <summary>Merges the pull request at the head that was read; what GitHub answered when it refuses.</summary>
        internal async Task<GitHubAnswer?> MergeAsync(SandboxProposal proposal, CancellationToken cancellation)
        {
            var merged = await Api.PutAsync(PullRequest(proposal.Number) + "/merge", Token, new JsonObject { [Sha] = proposal.Head }, cancellation).ConfigureAwait(false);
            if (merged.Is(405) || merged.Is(409) || merged.Is(422))
            {
                return merged;
            }

            Written(merged);
            // Left behind, the branch is moved by the next proposal.
            await Api.DeleteAsync(Path + "/git/refs/heads/" + proposal.Branch.Value, Token, cancellation).ConfigureAwait(false);
            return null;
        }

        internal async Task<JsonTree> WriteAsync(Task<GitHubAnswer> write) => Written(await write.ConfigureAwait(false));

        /// <summary>The body of an accepted write; one GitHub forbids (403) names the rights it needs.</summary>
        private JsonTree Written(GitHubAnswer answer) =>
            answer.Is(403) ? throw new SandboxRightMissingException([.. Rights.Select(right => right.Key + ": " + right.Value)]) : GitHubApp.Succeeded(answer);

        private async Task<JsonTree> GetAsync(string path, CancellationToken cancellation) =>
            GitHubApp.Succeeded(await Api.GetAsync(path, Token, cancellation).ConfigureAwait(false));

        private async Task<List<JsonTree>> FromAsync(BranchName branch, string state, CancellationToken cancellation) =>
            [.. (await GetAsync(Path + "/pulls?head=" + Uri.EscapeDataString(Repository.Split('/')[0] + ":" + branch.Value) + "&state=" + state, cancellation).ConfigureAwait(false)).Elements().Where(IsOfTheRepository)];

        private SandboxProposalState StateOf(JsonTree pullRequest, string main, JsonTree compared, WorkflowCheck check)
        {
            var mergeable = pullRequest.Path("mergeable_state").AsText("unknown");
            if (OutOfDate.Contains(mergeable) || pullRequest.Path("draft").AsBoolean(false) || pullRequest.Path(Base).Path("ref").AsText() != main
                || !compared.Path("commits").Elements().All(commit => commit.Path("author").Path("login").AsText(string.Empty) == Login))
            {
                return SandboxProposalState.Outdated;
            }

            if (check.Succeeded != true)
            {
                return check.Succeeded == false ? SandboxProposalState.Refused : SandboxProposalState.Waiting;
            }

            if (Mergeable.Contains(mergeable))
            {
                return SandboxProposalState.Ready;
            }

            return AskingForMore.Contains(mergeable) ? SandboxProposalState.Held : SandboxProposalState.Waiting;
        }

        /// <summary>What the check of the workflow concluded on this commit, each time it ran there: a success only when each run is one.</summary>
        private async Task<WorkflowCheck> CheckAsync(string commit, CancellationToken cancellation)
        {
            var runs = (await GetAsync(Path + "/commits/" + Uri.EscapeDataString(commit) + "/check-runs?check_name=" + SandboxWorkflow.Check + "&filter=latest", cancellation).ConfigureAwait(false))
                .Path("check_runs").Elements().Where(run => run.Path("app").Path("slug").AsText(string.Empty) == "github-actions").ToList();
            string[] conclusions = [.. runs.Select(run => run.Path("conclusion").AsText(string.Empty))];
            if (conclusions.Length == 0 || conclusions.Contains(string.Empty))
            {
                return new WorkflowCheck(null, null);
            }

            return new WorkflowCheck(conclusions.All(conclusion => conclusion == "success"),
                runs.Max(run => DateTimeOffset.Parse(run.Path("completed_at").AsText(), CultureInfo.InvariantCulture)));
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

        private static JsonObject Entry(string path, string holding, string? held) => new() { ["path"] = path, ["mode"] = "100644", ["type"] = "blob", [holding] = held };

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
            if ((await FromAsync(pullRequest.Branch, "open", cancellation).ConfigureAwait(false)).FirstOrDefault(open => open.Path(Base).Path("ref").AsText() == main) is { } open)
            {
                // A draft is never merged: another pull request takes its place.
                var draft = open.Path("draft").AsBoolean(false);
                await WriteAsync(Api.PatchAsync(PullRequest(open.Path(Number).AsLong(0)), Token, draft ? new JsonObject { ["state"] = "closed" } : words, cancellation)).ConfigureAwait(false);
                if (!draft)
                {
                    return;
                }
            }

            words[Head] = pullRequest.Branch.Value;
            words[Base] = main;
            var opened = await Api.PostAsync(Path + "/pulls", Token, words, cancellation).ConfigureAwait(false);
            // 422: another replica opened it meanwhile, from the same branch.
            if (!opened.Is(422))
            {
                Written(opened);
            }
        }
    }

    /// <summary>What the check of the workflow concluded, and when: nothing yet, a success, or anything else, a run cancelled or cut short included.</summary>
    private sealed record WorkflowCheck(bool? Succeeded, DateTimeOffset? At);
}
