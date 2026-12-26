using System.Globalization;
using System.Text.Json.Nodes;
using Foundry.Infrastructure.Forges;
using Foundry.Infrastructure.JsonTrees;

namespace Foundry.Infrastructure.GitHub;

/// <summary>
/// The exchanges Foundry has with the GitHub REST API at its configured base URL (<c>https://api.github.com</c>, or a
/// GitHub Enterprise Server's <c>https://github.example/api/v3</c>, base path kept). A bearer token only travels over
/// HTTPS; plain HTTP is accepted on the loopback interface only (a simulated GitHub in a test container). Each exchange,
/// body included, is bounded by the timeout and no lock is held while waiting; no answer in time is
/// <see cref="GitHubUnreachableException"/>. Tokens never appear in a message.
/// </summary>
internal sealed class GitHubApi
{
    private readonly ForgeHttp http;
    private readonly string @base;

    public GitHubApi(Uri api, TimeSpan timeout)
    {
        if (!ForgeHttp.Secure(api))
        {
            throw new ArgumentException("The GitHub API URL must use https, it receives the GitHub App's tokens: " + api.OriginalString);
        }
        http = new ForgeHttp(timeout);
        @base = ForgeHttp.Base(api);
    }

    public Task<GitHubAnswer> GetAsync(string path, string bearer, CancellationToken cancellation) =>
        SendAsync(HttpMethod.Get, path, bearer, null, cancellation);

    public Task<GitHubAnswer> PostAsync(string path, string bearer, JsonNode body, CancellationToken cancellation) =>
        SendAsync(HttpMethod.Post, path, bearer, body, cancellation);

    public Task<GitHubAnswer> PutAsync(string path, string bearer, JsonNode body, CancellationToken cancellation) =>
        SendAsync(HttpMethod.Put, path, bearer, body, cancellation);

    public Task<GitHubAnswer> PatchAsync(string path, string bearer, JsonNode body, CancellationToken cancellation) =>
        SendAsync(HttpMethod.Patch, path, bearer, body, cancellation);

    public Task<GitHubAnswer> DeleteAsync(string path, string bearer, CancellationToken cancellation) =>
        SendAsync(HttpMethod.Delete, path, bearer, null, cancellation);

    /// <summary>
    /// The identifier of the repository this answer leads to, once renamed (301): only when it leads to that <paramref name="route"/> of this very API,
    /// <c>https://api.github.com/repositories/812801/installation</c>. None for any other place: a token is never sent there.
    /// </summary>
    public long? RenamedTo(GitHubAnswer answer, string route)
    {
        var (start, place) = (new Uri(@base + "/repositories/").AbsoluteUri, answer.Location?.AbsoluteUri ?? string.Empty);
        return answer.Is(301) && place.Length > start.Length + route.Length
            && place.StartsWith(start, StringComparison.Ordinal) && place.EndsWith(route, StringComparison.Ordinal)
            && long.TryParse(place[start.Length..^route.Length], NumberStyles.None, CultureInfo.InvariantCulture, out var id) ? id : null;
    }

    private async Task<GitHubAnswer> SendAsync(HttpMethod method, string path, string bearer, JsonNode? body, CancellationToken cancellation)
    {
        using var request = ForgeHttp.Request(method, @base + path, Headers(bearer), body);
        try
        {
            var (status, text, location) = await http.SendAsync(request, cancellation).ConfigureAwait(false);
            return new GitHubAnswer(status, Body(text)) { Location = location is null ? null : new Uri(request.RequestUri!, location) };
        }
        catch (Exception unreachable) when ((ForgeHttp.Unanswered(unreachable) || unreachable is FormatException) && !cancellation.IsCancellationRequested)
        {
            throw new GitHubUnreachableException(unreachable);
        }
    }

    private static KeyValuePair<string, string>[] Headers(string bearer) =>
    [
        new("Accept", "application/vnd.github+json"),
        new("X-GitHub-Api-Version", "2022-11-28"),
        new("Authorization", "Bearer " + bearer),
    ];

    /// <summary>The JSON body; none when there is no body. A body that is not JSON is <see cref="FormatException"/>.</summary>
    private static JsonTree Body(string text) => string.IsNullOrWhiteSpace(text) ? JsonTree.Missing : JsonTree.Read(text);
}
