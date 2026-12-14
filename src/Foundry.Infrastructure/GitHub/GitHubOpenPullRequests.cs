using System.Globalization;
using System.Text;
using Foundry.Application.Shared.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.JsonTrees;

namespace Foundry.Infrastructure.GitHub;

/// <summary>
/// Reads, as the GitHub App, the pull requests of a repository bound to a team space (FR-301), with a token that may only
/// read contents and pull requests: the Anti-Corruption Layer between <see cref="IRepositoryPullRequestsGateway"/> and
/// GitHub's pull request API. Those open (<c>GET /repos/{owner}/{repo}/pulls?state=open</c>, the first
/// <see cref="PageSize"/>, drafts included, whatever their base), with their address and head commit; the files one of
/// them changes and does not remove (<c>GET …/pulls/{number}/files</c>, the first <see cref="PageSize"/>), that may be a
/// contract (<c>.yaml</c>, <c>.yml</c>, <c>.json</c>), read at its head commit (<c>GET …/contents/{path}?ref={sha}</c>,
/// base64), a fork's included; and what became of one (<c>GET …/pulls/{number}</c>): open, merged on its
/// <c>merged_at</c>, or closed without a merge; another state, or merged without a readable <c>merged_at</c>, has no
/// outcome. A repository of another forge, or one the App is not installed on, holds none; a pull
/// request GitHub does not know has no outcome. GitHub not answering in time, or answering an error, is
/// <see cref="RepositoryUnavailableException"/>.
/// </summary>
internal sealed class GitHubOpenPullRequests(GitHubApp app) : IRepositoryPullRequestsGateway
{
    /// <summary>The most pull requests, and files of one, read from one answer.</summary>
    public const int PageSize = 100;

    private static readonly string[] ContractExtensions = [".yaml", ".yml", ".json"];

    public IReadOnlyList<OpenPullRequest> OpenOn(RepositoryName repository) =>
        Read<IReadOnlyList<OpenPullRequest>>(repository, [], (path, token) => OpenedOf(app.Api.Get(OpenPath(path), token)));

    public IReadOnlyList<PullRequestContract> ContractsOf(RepositoryName repository, OpenPullRequest pullRequest) =>
        Read<IReadOnlyList<PullRequestContract>>(repository, [], (path, token) =>
            [.. FilesOf(app.Api.Get(FilesPath(path, pullRequest.Number), token)).Select(file => Contract(path, file, pullRequest.Head, token)).OfType<PullRequestContract>()]);

    public PullRequestOutcome? OutcomeOf(RepositoryName repository, int number) =>
        Read<PullRequestOutcome?>(repository, null, (path, token) => Outcome(app.Api.Get(path + "/pulls/" + Number(number), token)));

    public async ValueTask<IReadOnlyList<OpenPullRequest>> OpenOnAsync(RepositoryName repository, CancellationToken cancellationToken) =>
        await ReadAsync<IReadOnlyList<OpenPullRequest>>(repository, [], async (path, token) =>
            OpenedOf(await app.Api.GetAsync(OpenPath(path), token, cancellationToken).ConfigureAwait(false)), cancellationToken).ConfigureAwait(false);

    public async ValueTask<IReadOnlyList<PullRequestContract>> ContractsOfAsync(
        RepositoryName repository,
        OpenPullRequest pullRequest,
        CancellationToken cancellationToken) =>
        await ReadAsync<IReadOnlyList<PullRequestContract>>(repository, [], async (path, token) =>
        {
            var contracts = new List<PullRequestContract>();
            foreach (var file in FilesOf(await app.Api.GetAsync(FilesPath(path, pullRequest.Number), token, cancellationToken).ConfigureAwait(false)))
            {
                if (await ContractAsync(path, file, pullRequest.Head, token, cancellationToken).ConfigureAwait(false) is { } contract)
                {
                    contracts.Add(contract);
                }
            }
            return contracts;
        }, cancellationToken).ConfigureAwait(false);

    public async ValueTask<PullRequestOutcome?> OutcomeOfAsync(RepositoryName repository, int number, CancellationToken cancellationToken) =>
        await ReadAsync<PullRequestOutcome?>(repository, null, async (path, token) =>
            Outcome(await app.Api.GetAsync(path + "/pulls/" + Number(number), token, cancellationToken).ConfigureAwait(false)), cancellationToken).ConfigureAwait(false);

    private T Read<T>(RepositoryName repository, T none, Func<string, string, T> read)
    {
        try
        {
            if (repository.Forge != Forge.GitHub || app.InstallationOn(repository) is not { } installation)
            {
                return none;
            }
            return read("/repos/" + repository.Value, app.TokenFor(installation, repository, GitHubApp.ReadPullRequests).Value);
        }
        catch (GitHubUnreachableException unreachable)
        {
            throw new RepositoryUnavailableException(Forge.GitHub, unreachable);
        }
    }

    /// <summary>The asynchronous form of <see cref="Read{T}"/>: the same installation and token, read without blocking.</summary>
    private async Task<T> ReadAsync<T>(RepositoryName repository, T none, Func<string, string, Task<T>> read, CancellationToken cancellation)
    {
        try
        {
            if (repository.Forge != Forge.GitHub
                || await app.InstallationOnAsync(repository, cancellation).ConfigureAwait(false) is not { } installation)
            {
                return none;
            }
            var token = await app.TokenForAsync(installation, repository, GitHubApp.ReadPullRequests, cancellation).ConfigureAwait(false);
            return await read("/repos/" + repository.Value, token.Value).ConfigureAwait(false);
        }
        catch (GitHubUnreachableException unreachable)
        {
            throw new RepositoryUnavailableException(Forge.GitHub, unreachable);
        }
    }

    /// <summary>A pull request listed open; none when GitHub gives it no number, no address or no head commit.</summary>
    private static string OpenPath(string path) => path + "/pulls?state=open&per_page=" + PageSize.ToString(CultureInfo.InvariantCulture);

    private static string FilesPath(string path, int number) => path + "/pulls/" + Number(number) + "/files?per_page=" + PageSize.ToString(CultureInfo.InvariantCulture);

    private static IReadOnlyList<OpenPullRequest> OpenedOf(GitHubAnswer answer) =>
        [.. GitHubApp.Succeeded(answer).Elements().Take(PageSize).Select(Listed).OfType<OpenPullRequest>()];

    /// <summary>The names of the files one answer lists that may be a contract, the ones a pull request does not remove.</summary>
    private static IEnumerable<string> FilesOf(GitHubAnswer answer) =>
        GitHubApp.Succeeded(answer).Elements()
            .Take(PageSize)
            .Where(file => file.Path("status").AsText() != "removed" && IsContract(file.Path("filename").AsText()))
            .Select(file => file.Path("filename").AsText());

    /// <summary>A pull request listed open; none when GitHub gives it no number, no address or no head commit.</summary>
    private static OpenPullRequest? Listed(JsonTree pullRequest)
    {
        var number = pullRequest.Path("number").AsLong(0);
        var head = pullRequest.Path("head").Path("sha").AsText(string.Empty);
        return number is > 0 and <= int.MaxValue && head.Length > 0 && Uri.TryCreate(pullRequest.Path("html_url").AsText(string.Empty), UriKind.Absolute, out var address)
            ? new OpenPullRequest((int)number, address, head)
            : null;
    }

    private PullRequestContract? Contract(string repository, string file, string head, string token) =>
        ContractOf(file, app.Api.Get(ContentPath(repository, file, head), token));

    private async Task<PullRequestContract?> ContractAsync(string repository, string file, string head, string token, CancellationToken cancellation) =>
        ContractOf(file, await app.Api.GetAsync(ContentPath(repository, file, head), token, cancellation).ConfigureAwait(false));

    private static string ContentPath(string repository, string file, string head) =>
        repository + "/contents/" + Escaped(file) + "?ref=" + Uri.EscapeDataString(head);

    private static PullRequestContract? ContractOf(string file, GitHubAnswer answer)
    {
        var content = GitHubApp.Succeeded(answer);
        return content.Path("type").AsText() == "file" && content.Path("encoding").AsText() == "base64"
            ? new PullRequestContract(file, Encoding.UTF8.GetString(Convert.FromBase64String(content.Path("content").AsText())))
            : null;
    }

    private static PullRequestOutcome? Outcome(GitHubAnswer answer)
    {
        if (answer.Is(404))
        {
            return null;
        }
        var pullRequest = GitHubApp.Succeeded(answer);
        return (pullRequest.Path("state").AsText(), pullRequest.Path("merged").AsBoolean(false)) switch
        {
            ("open", _) => new PullRequestOutcome(PullRequestState.Open, null),
            ("closed", false) => new PullRequestOutcome(PullRequestState.Closed, null),
            ("closed", true) when DateTimeOffset.TryParse(pullRequest.Path("merged_at").AsText(), CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var merged) => new PullRequestOutcome(PullRequestState.Merged, merged),
            _ => null,
        };
    }

    private static bool IsContract(string file) => ContractExtensions.Any(extension => file.EndsWith(extension, StringComparison.OrdinalIgnoreCase));

    private static string Escaped(string file) => string.Join('/', file.Split('/').Select(Uri.EscapeDataString));

    private static string Number(int number) => number.ToString(CultureInfo.InvariantCulture);
}
