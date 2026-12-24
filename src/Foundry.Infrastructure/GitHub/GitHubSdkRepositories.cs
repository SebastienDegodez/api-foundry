using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.GitHub;

/// <summary>
/// An SDK repository on GitHub, as the GitHub App reads it (EP-007): the rights the organisation granted the App's
/// installation on the repository (<c>GET /repos/{owner}/{repo}/installation</c>, as the App, no token of an installation:
/// none when the App is not installed there), then, with a token of that installation limited to the repository and to
/// <c>contents: read</c>, the root of its default branch (<c>GET /repos/{owner}/{repo}/git/trees/HEAD</c>, not recursive:
/// a repository without a commit, 409, holds nothing). Never creates a repository. Any other answer of GitHub is
/// <see cref="SdkRepositoryForgeUnavailableException"/>.
/// </summary>
internal sealed class GitHubSdkRepositories(GitHubApp app) : ISdkRepositoryForgesGateway
{
    private const int EmptyRepository = 409;

    public Task<RepositoryName?> NameOfAsync(RepositoryName repository, CancellationToken cancellationToken) => Task.FromResult<RepositoryName?>(repository);

    public async Task<ForgeRights?> RightsOnAsync(RepositoryName repository, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(repository);
        try
        {
            return await app.InstallationOnAsync(repository, cancellationToken).ConfigureAwait(false) is { } installation
                ? new ForgeRights(installation.Writes())
                : null;
        }
        catch (GitHubUnreachableException unreachable)
        {
            throw new SdkRepositoryForgeUnavailableException(Forge.GitHub, unreachable);
        }
    }

    public async Task<RepositoryRoot> RootOfAsync(RepositoryName repository, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(repository);
        try
        {
            var installation = await app.InstallationOnAsync(repository, cancellationToken).ConfigureAwait(false)
                ?? throw new SdkRepositoryNotReachableException(repository);
            var token = await app.TokenForAsync(installation, repository, GitHubApp.ReadContents, cancellationToken).ConfigureAwait(false);
            return RootOf(await app.Api.GetAsync("/repos/" + repository.Value + "/git/trees/HEAD", token.Value, cancellationToken).ConfigureAwait(false));
        }
        catch (GitHubUnreachableException unreachable)
        {
            throw new SdkRepositoryForgeUnavailableException(Forge.GitHub, unreachable);
        }
    }

    private static RepositoryRoot RootOf(GitHubAnswer answer) => answer.Is(EmptyRepository)
        ? RepositoryRoot.Empty
        : new RepositoryRoot(GitHubApp.Succeeded(answer).Path("tree").Elements()
            .Select(entry => new RootEntry(entry.Path("path").AsText(string.Empty), entry.Path("type").AsText(string.Empty) == "tree")));
}
