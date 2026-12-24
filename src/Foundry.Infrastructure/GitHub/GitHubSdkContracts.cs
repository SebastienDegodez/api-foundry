using System.Text.Json.Nodes;
using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Forges;
using Foundry.Infrastructure.JsonTrees;

namespace Foundry.Infrastructure.GitHub;

/// <summary>
/// The contracts SDK repositories are regenerated from, on GitHub, as the GitHub App (EP-007). It reads the repository of a
/// contract with a token limited to it and to <c>contents: read</c>: the last commits that changed the file (<c>GET
/// /repos/{owner}/{repo}/commits?path=…&amp;sha=…</c>), and the file at one of them (<c>GET …/contents/{path}?ref={commit}</c>,
/// base64, or its blob <c>GET …/git/blobs/{sha}</c> beyond the size GitHub answers there). It starts the CI of an SDK repository
/// by an event of its own (<c>POST …/dispatches</c>, <c>foundry-contract</c>), with a token limited to that repository and to
/// <c>contents: write</c>, the right GitHub asks for it; the event names the API, the version, the repository and the commit of
/// the contract, never a token. What a repository is known by is its <c>id</c> and its <c>default_branch</c> (<c>GET
/// /repos/{owner}/{repo}</c>). An event GitHub forbids (403) is <see cref="SdkRepositoryRightMissingException"/>; a repository
/// the App is not installed on, <see cref="SdkRepositoryNotReachableException"/> when it is to be written to, else none.
/// </summary>
internal sealed class GitHubSdkContracts(GitHubApp app) : ISdkContractForge
{
    /// <summary>The event the CI of an SDK repository starts on.</summary>
    public const string Event = "foundry-contract";

    /// <summary>What starting the CI of a repository by an event needs.</summary>
    public static readonly IReadOnlyList<KeyValuePair<string, string>> StartWorkflows = [new("contents", "write")];

    /// <summary>The commits looked at for the version Microcks imported: a contract that changed more since is found at the next one.</summary>
    private const string Recent = "10";

    public async Task<IReadOnlyList<ContractCommit>> CommitsOfAsync(ContractSource source, string? revision, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(source);
        var on = revision is null ? string.Empty : "&sha=" + Uri.EscapeDataString(revision);
        var listed = await ReadAsync(source.Repository, "/commits?path=" + Uri.EscapeDataString(source.Path.Value) + on + "&per_page=" + Recent, cancellationToken).ConfigureAwait(false);
        return [.. (listed?.Elements() ?? []).Select(commit => new ContractCommit(commit.Path("sha").AsText()))];
    }

    public async Task<byte[]?> FileAtAsync(ContractOrigin origin, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(origin);
        var (repository, path) = (origin.Source.Repository, string.Join('/', origin.Source.Path.Value.Split('/').Select(Uri.EscapeDataString)));
        var file = await ReadAsync(repository, "/contents/" + path + "?ref=" + origin.Commit.Value, cancellationToken).ConfigureAwait(false);
        if (file is null || file.Path("type").AsText(string.Empty) != "file")
        {
            return null;
        }

        var content = file.Path("encoding").AsText(string.Empty) == "base64"
            ? file
            : await ReadAsync(repository, "/git/blobs/" + Uri.EscapeDataString(file.Path("sha").AsText()), cancellationToken).ConfigureAwait(false);
        return content is null ? null : Convert.FromBase64String(content.Path("content").AsText());
    }

    public async Task StartAsync(SdkRepository repository, ContractRevision contract, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(repository);
        ArgumentNullException.ThrowIfNull(contract);
        var given = repository.Repository;
        await AnsweredAsync(async () =>
        {
            var installation = await app.InstallationOnAsync(given, cancellationToken).ConfigureAwait(false) ?? throw new SdkRepositoryNotReachableException(given);
            var token = await app.TokenForAsync(installation, given, StartWorkflows, cancellationToken).ConfigureAwait(false);
            var answer = await app.Api.PostAsync("/repos/" + given.Value + "/dispatches", token.Value, new JsonObject
            {
                ["event_type"] = Event,
                ["client_payload"] = new JsonObject
                {
                    ["api"] = repository.Target.Api.Value,
                    ["version"] = contract.Version.Value,
                    ["repository"] = contract.Origin.Source.Repository.Value,
                    ["commit"] = contract.Origin.Commit.Value,
                },
            }, cancellationToken).ConfigureAwait(false);
            return answer.Is(403)
                ? throw new SdkRepositoryRightMissingException([.. StartWorkflows.Select(right => right.Key + ": " + right.Value)])
                : GitHubApp.Succeeded(answer);
        }).ConfigureAwait(false);
    }

    public async Task<SdkRepositoryIdentity?> IdentityOfAsync(RepositoryName repository, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(repository);
        return await ReadAsync(repository, string.Empty, cancellationToken).ConfigureAwait(false) is { } known
            && known.Path("id").AsLong(0) is > 0 and var id
            && known.Path("default_branch").AsText(string.Empty) is { Length: > 0 } branch
            ? new SdkRepositoryIdentity(id.ToString(System.Globalization.CultureInfo.InvariantCulture), branch)
            : null;
    }

    /// <summary>A read of a repository the App is installed on; none where it is not, or when GitHub answers 404, 409 (no commit) or 422 (no such commit).</summary>
    private Task<JsonTree?> ReadAsync(RepositoryName repository, string path, CancellationToken cancellationToken) => AnsweredAsync(async () =>
    {
        if (await app.InstallationOnAsync(repository, cancellationToken).ConfigureAwait(false) is not { } installation)
        {
            return null;
        }

        var token = await app.TokenForAsync(installation, repository, GitHubApp.ReadContents, cancellationToken).ConfigureAwait(false);
        var answer = await app.Api.GetAsync("/repos/" + repository.Value + path, token.Value, cancellationToken).ConfigureAwait(false);
        return answer.Is(404) || answer.Is(409) || answer.Is(422) ? null : GitHubApp.Succeeded(answer);
    });

    private static async Task<T> AnsweredAsync<T>(Func<Task<T>> exchange)
    {
        try
        {
            return await exchange().ConfigureAwait(false);
        }
        catch (Exception unreadable) when (unreadable is GitHubUnreachableException or FormatException or ContractCommitInvalidException)
        {
            throw new SdkRepositoryForgeUnavailableException(Forge.GitHub, unreadable);
        }
    }
}
