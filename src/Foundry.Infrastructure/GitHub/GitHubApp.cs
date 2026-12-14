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

    public GitHubApi Api => api;

    /// <summary>
    /// The App's installation on this repository; none when the App is not installed on it (GitHub answers 404).
    /// <see cref="GitHubUnreachableException"/> when GitHub answers anything else than a success.
    /// </summary>
    public Installation? InstallationOn(RepositoryName repository) => InstallationOf(api.Get(InstallationPath(repository), AppToken()));

    /// <summary>The asynchronous form of <see cref="InstallationOn"/>: the same installation, read without blocking.</summary>
    public async Task<Installation?> InstallationOnAsync(RepositoryName repository, CancellationToken cancellation) =>
        InstallationOf(await api.GetAsync(InstallationPath(repository), AppToken(), cancellation).ConfigureAwait(false));

    /// <summary>A token of this installation, limited to this repository and to these permissions.</summary>
    public InstallationToken TokenFor(Installation installation, RepositoryName repository, IReadOnlyList<KeyValuePair<string, string>> permissions) =>
        TokenOf(api.Post(TokenPath(installation), AppToken(), TokenRequest(repository, permissions)));

    /// <summary>The asynchronous form of <see cref="TokenFor"/>: the same token, requested without blocking.</summary>
    public async Task<InstallationToken> TokenForAsync(
        Installation installation,
        RepositoryName repository,
        IReadOnlyList<KeyValuePair<string, string>> permissions,
        CancellationToken cancellation) =>
        TokenOf(await api.PostAsync(TokenPath(installation), AppToken(), TokenRequest(repository, permissions), cancellation).ConfigureAwait(false));

    private static string InstallationPath(RepositoryName repository) => "/repos/" + repository.Value + "/installation";

    private static string TokenPath(Installation installation) =>
        "/app/installations/" + installation.Id.ToString(CultureInfo.InvariantCulture) + "/access_tokens";

    private static JsonObject TokenRequest(RepositoryName repository, IReadOnlyList<KeyValuePair<string, string>> permissions)
    {
        var granted = new JsonObject();
        foreach (var permission in permissions)
        {
            granted[permission.Key] = permission.Value;
        }
        return new JsonObject
        {
            ["repositories"] = new JsonArray(Name(repository)),
            ["permissions"] = granted,
        };
    }

    /// <summary>The installation an answer names; none when GitHub answers 404.</summary>
    private static Installation? InstallationOf(GitHubAnswer installation)
    {
        if (installation.Is(404))
        {
            return null;
        }
        var found = Succeeded(installation);
        return new Installation(found.Path("id").AsLong(0), found.Path("permissions"));
    }

    private static InstallationToken TokenOf(GitHubAnswer answer) => new(Succeeded(answer).Path("token").AsText());

    /// <summary>The body of a successful answer; any other is <see cref="GitHubUnreachableException"/>.</summary>
    public static JsonTree Succeeded(GitHubAnswer answer) =>
        answer.Succeeded() ? answer.Body : throw new GitHubUnreachableException("GitHub answered " + answer.Status);

    private string AppToken() => key.Token(clock.GetUtcNow());

    private static string Name(RepositoryName repository)
    {
        var value = repository.Value;
        return value[(value.LastIndexOf('/') + 1)..];
    }
}
