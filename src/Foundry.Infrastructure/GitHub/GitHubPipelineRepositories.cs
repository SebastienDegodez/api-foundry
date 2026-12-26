using System.Globalization;
using Foundry.Application.Access;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Forges;
using Foundry.Infrastructure.JsonTrees;

namespace Foundry.Infrastructure.GitHub;

/// <summary>
/// The repositories whose pipeline reads a contract, on GitHub, as the GitHub App (EP-007): the <c>id</c> of the repository, that of its owner, and its
/// <c>default_branch</c>, with the name it now has, <c>full_name</c> (<c>GET /repos/{owner}/{repo}</c>), read with a token limited to it and to
/// <c>contents: read</c>. One asked by the name it had before it was renamed is followed by its identifier (<see cref="GitHubApp.LocateAsync"/>). None
/// when the App is not installed on it, when GitHub does not find it, or when what it answers lacks one of the four.
/// </summary>
internal sealed class GitHubPipelineRepositories(GitHubApp app) : IPipelineRepositories
{
    public async Task<ForgeRepository?> FindAsync(RepositoryName repository, CancellationToken cancellationToken)
    {
        try
        {
            return await app.LocateAsync(repository, cancellationToken).ConfigureAwait(false) is var (installation, address)
                ? await ReadAsync(installation, address, cancellationToken).ConfigureAwait(false)
                : null;
        }
        catch (Exception unreadable) when (unreadable is GitHubUnreachableException or FormatException or RepositoryLocationInvalidException)
        {
            throw new PipelineForgeUnavailableException(unreadable);
        }
    }

    private async Task<ForgeRepository?> ReadAsync(Installation installation, RepositoryAddress repository, CancellationToken cancellationToken)
    {
        var token = await app.TokenForAsync(installation, repository, GitHubApp.ReadContents, cancellationToken).ConfigureAwait(false);
        var answer = await app.Api.GetAsync(repository.Path, token.Value, cancellationToken).ConfigureAwait(false);
        if (answer.Is(404))
        {
            return null;
        }

        var known = GitHubApp.Succeeded(answer);
        return known.Path("id").AsLong(0) is > 0 and var id && known.Path("owner").Path("id").AsLong(0) is > 0 and var account
            && known.Path("default_branch").AsText(string.Empty) is { Length: > 0 } branch
            && known.Path("full_name").AsText(string.Empty) is { Length: > 0 } name
            ? new ForgeRepository(new ForgeRepositoryId(Text(id), Text(account)), new DefaultBranch(new RepositoryName(Forge.GitHub, name), branch))
            : null;
    }

    private static string Text(long id) => id.ToString(CultureInfo.InvariantCulture);
}
