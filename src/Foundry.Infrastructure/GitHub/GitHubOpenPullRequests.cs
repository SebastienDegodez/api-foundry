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
        Read<IReadOnlyList<OpenPullRequest>>(repository, [], (path, token) =>
            [.. GitHubApp.Succeeded(app.Api.Get(path + "/pulls?state=open&per_page=" + PageSize.ToString(CultureInfo.InvariantCulture), token)).Elements()
                .Take(PageSize)
                .Select(Listed)
                .OfType<OpenPullRequest>()]);

    public IReadOnlyList<PullRequestContract> ContractsOf(RepositoryName repository, OpenPullRequest pullRequest) =>
        Read<IReadOnlyList<PullRequestContract>>(repository, [], (path, token) =>
            [.. GitHubApp.Succeeded(app.Api.Get(path + "/pulls/" + Number(pullRequest.Number) + "/files?per_page=" + PageSize.ToString(CultureInfo.InvariantCulture), token)).Elements()
                .Take(PageSize)
                .Where(file => file.Path("status").AsText() != "removed" && IsContract(file.Path("filename").AsText()))
                .Select(file => Contract(path, file.Path("filename").AsText(), pullRequest.Head, token))
                .OfType<PullRequestContract>()]);

    public PullRequestOutcome? OutcomeOf(RepositoryName repository, int number) =>
        Read<PullRequestOutcome?>(repository, null, (path, token) => Outcome(app.Api.Get(path + "/pulls/" + Number(number), token)));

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

    /// <summary>A pull request listed open; none when GitHub gives it no number, no address or no head commit.</summary>
    private static OpenPullRequest? Listed(JsonTree pullRequest)
    {
        var number = pullRequest.Path("number").AsLong(0);
        var head = pullRequest.Path("head").Path("sha").AsText(string.Empty);
        return number is > 0 and <= int.MaxValue && head.Length > 0 && Uri.TryCreate(pullRequest.Path("html_url").AsText(string.Empty), UriKind.Absolute, out var address)
            ? new OpenPullRequest((int)number, address, head)
            : null;
    }

    private PullRequestContract? Contract(string repository, string file, string head, string token)
    {
        var content = GitHubApp.Succeeded(app.Api.Get(repository + "/contents/" + Escaped(file) + "?ref=" + Uri.EscapeDataString(head), token));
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
