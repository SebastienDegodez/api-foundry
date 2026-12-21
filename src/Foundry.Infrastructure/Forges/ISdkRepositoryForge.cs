using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Forges;

/// <summary>
/// What a forge answers and does, as Foundry's application, for the initialisation of an SDK repository (EP-007): the text of
/// the manifest its default branch holds, the pull request open from a branch, and the opening of the pull request of the
/// initialisation. A forge that cannot be reached is <c>SdkRepositoryForgeUnavailableException</c>.
/// </summary>
internal interface ISdkRepositoryForge
{
    /// <summary>The text of <paramref name="path"/> on the default branch of the repository; none when it holds no such file, or no commit.</summary>
    Task<string?> FileOnDefaultBranchAsync(RepositoryName repository, string path, CancellationToken cancellationToken);

    /// <summary>The address of the pull request open from this branch; none.</summary>
    Task<Uri?> OpenFromAsync(RepositoryName repository, BranchName branch, CancellationToken cancellationToken);

    /// <summary>Opens the pull request onto the default branch, which a repository without a commit gets first.</summary>
    Task OpenAsync(RepositoryName repository, SdkPullRequest pullRequest, CancellationToken cancellationToken);
}

/// <summary>The pull request of an initialisation: its branch, its title, its body and its files.</summary>
internal sealed record SdkPullRequest(BranchName Branch, string Title, string Body, IReadOnlyList<SdkFile> Files);
