using System.Globalization;
using System.Text.Json.Nodes;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.JsonTrees;

namespace Foundry.Infrastructure.GitHub;

/// <summary>
/// Foundry as a GitHub App on a repository: it finds the App's installation on the repository and the permissions granted
/// to it (<c>GET /repos/{owner}/{repo}/installation</c>, as the App), then takes an installation token limited to that
/// repository and to the permissions one exchange needs, least privilege
/// (<c>POST /app/installations/{id}/access_tokens</c>). A short-lived token per request: none is kept.
/// </summary>
internal sealed class GitHubApp(GitHubApi api, GitHubAppKey key, TimeProvider clock)
{
    /// <summary>What reading a contract needs: <c>contents: read</c>.</summary>
    public static readonly IReadOnlyList<KeyValuePair<string, string>> ReadContents = [new("contents", "read")];

    /// <summary>What reading the pull requests of a repository and their files needs: <c>contents: read</c>, <c>pull_requests: read</c>.</summary>
    public static readonly IReadOnlyList<KeyValuePair<string, string>> ReadPullRequests = [new("contents", "read"), new("pull_requests", "read")];

    /// <summary>What opening a pull request needs: <c>contents: write</c>, <c>pull_requests: write</c>.</summary>
    public static readonly IReadOnlyList<KeyValuePair<string, string>> WritePullRequest = [new("contents", "write"), new("pull_requests", "write")];

    private const string InstallationRoute = "/installation";

    public GitHubApi Api => api;

    /// <summary>
    /// The App's installation on this repository; none when the App is not installed on it (GitHub answers 404).
    /// <see cref="GitHubUnreachableException"/> when GitHub answers anything else than a success.
    /// </summary>
    public async Task<Installation?> InstallationOnAsync(RepositoryName repository, CancellationToken cancellation) =>
        InstallationOf(await InstallationAtAsync(new RepositoryAddress(repository, null), cancellation).ConfigureAwait(false));

    /// <summary>
    /// The App's installation on this repository, and where GitHub answers of it: at its identifier when it was renamed, which GitHub says (301) and which
    /// is followed once, on this very API alone (<see cref="GitHubApi.RenamedTo"/>). None when the App is not installed on it, or when GitHub leads elsewhere.
    /// </summary>
    public async Task<(Installation Installation, RepositoryAddress Address)?> LocateAsync(RepositoryName repository, CancellationToken cancellation)
    {
        var address = new RepositoryAddress(repository, null);
        var answer = await InstallationAtAsync(address, cancellation).ConfigureAwait(false);
        if (answer.Is(301))
        {
            if (api.RenamedTo(answer, InstallationRoute) is not { } renamed)
            {
                return null;
            }

            address = address with { Id = renamed };
            answer = await InstallationAtAsync(address, cancellation).ConfigureAwait(false);
        }

        return InstallationOf(answer) is { } installation ? (installation, address) : null;
    }

    /// <summary>A token of this installation, limited to this repository and to these permissions.</summary>
    public Task<InstallationToken> TokenForAsync(
        Installation installation,
        RepositoryName repository,
        IReadOnlyList<KeyValuePair<string, string>> permissions,
        CancellationToken cancellation) =>
        TokenForAsync(installation, new RepositoryAddress(repository, null), permissions, cancellation);

    /// <summary>The same, for a repository that may have been renamed.</summary>
    public async Task<InstallationToken> TokenForAsync(
        Installation installation,
        RepositoryAddress repository,
        IReadOnlyList<KeyValuePair<string, string>> permissions,
        CancellationToken cancellation) =>
        TokenOf(await api.PostAsync(TokenPath(installation), AppToken(), TokenRequest(repository, permissions), cancellation).ConfigureAwait(false));

    private Task<GitHubAnswer> InstallationAtAsync(RepositoryAddress repository, CancellationToken cancellation) =>
        api.GetAsync(repository.Path + InstallationRoute, AppToken(), cancellation);

    private static string TokenPath(Installation installation) =>
        "/app/installations/" + installation.Id.ToString(CultureInfo.InvariantCulture) + "/access_tokens";

    private static JsonObject TokenRequest(RepositoryAddress repository, IReadOnlyList<KeyValuePair<string, string>> permissions)
    {
        var granted = new JsonObject();
        foreach (var permission in permissions)
        {
            granted[permission.Key] = permission.Value;
        }
        return new JsonObject([repository.Limit(), new("permissions", granted)]);
    }

    /// <summary>The installation an answer names; none when GitHub answers 404.</summary>
    private static Installation? InstallationOf(GitHubAnswer installation)
    {
        if (installation.Is(404))
        {
            return null;
        }
        var found = Succeeded(installation);
        return new Installation(found.Path("id").AsLong(0), found.Path("permissions")) { Login = found.Path("app_slug").AsText(string.Empty) + "[bot]" };
    }

    private static InstallationToken TokenOf(GitHubAnswer answer) => new(Succeeded(answer).Path("token").AsText());

    /// <summary>The body of a successful answer; any other is <see cref="GitHubUnreachableException"/>.</summary>
    public static JsonTree Succeeded(GitHubAnswer answer) =>
        answer.Succeeded() ? answer.Body : throw new GitHubUnreachableException("GitHub answered " + answer.Status);

    private string AppToken() => key.Token(clock.GetUtcNow());
}
