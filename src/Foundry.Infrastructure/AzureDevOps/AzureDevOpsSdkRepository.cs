using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.JsonTrees;

namespace Foundry.Infrastructure.AzureDevOps;

/// <summary>
/// An SDK repository as Azure DevOps knows it (EP-007): its id, the id of its project, its default branch
/// (<c>refs/heads/main</c>; <c>refs/heads/main</c> too when Azure DevOps names none, for a repository without a commit) and its
/// web address.
/// </summary>
internal sealed record AzureDevOpsSdkRepository(AzureDevOpsRepository Named, string Id, string Project, string DefaultBranch, string Web)
{
    public const string Heads = "refs/heads/";

    /// <summary>The repository; none when it does not exist, or Foundry's identity does not see it. A token refused may not read the code.</summary>
    public static async Task<AzureDevOpsSdkRepository?> FindAsync(AzureDevOpsApi api, RepositoryName repository, CancellationToken cancellation)
    {
        var named = AzureDevOpsRepository.Of(repository) ?? throw new SdkRepositoryForgeNotServedException(repository.Forge);
        var found = await api.GetAsync(named.Path(), cancellation).ConfigureAwait(false);
        if (found.Is(404))
        {
            return null;
        }

        var body = Granted(found, AzureDevOpsRight.ReadCode);
        return new AzureDevOpsSdkRepository(named, body.Path("id").AsText(), body.Path("project").Path("id").AsText(),
            body.Path("defaultBranch").AsText(Heads + "main"), body.Path("webUrl").AsText());
    }

    /// <summary><c>/{organization}/{project}/_apis/git/repositories/{id}</c>.</summary>
    public string Path => Named.Path(Id);

    /// <summary>The body of an accepted exchange; one Azure DevOps forbids names the right it needs.</summary>
    public static JsonTree Granted(AzureDevOpsAnswer answer, string right) =>
        answer.Forbidden() ? throw new SdkRepositoryRightMissingException([right]) : answer.SucceededBody();

    /// <summary>What an exchange answers; <see cref="SdkRepositoryForgeUnavailableException"/> when Azure DevOps does not.</summary>
    public static async Task<T> AnsweredAsync<T>(Func<Task<T>> exchange)
    {
        try
        {
            return await exchange().ConfigureAwait(false);
        }
        catch (AzureDevOpsUnreachableException unreachable)
        {
            throw new SdkRepositoryForgeUnavailableException(Forge.AzureDevOps, unreachable);
        }
    }
}
