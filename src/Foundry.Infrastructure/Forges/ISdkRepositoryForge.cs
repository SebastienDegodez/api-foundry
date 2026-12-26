using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Forges;

/// <summary>
/// What a forge answers and does, as Foundry's application, for the initialisation of an SDK repository (EP-007): in one read
/// of the repository, the text of the manifest its default branch holds, else the pull request open from the branch of the
/// initialisation; apart, the regeneration a pull request proposes, which only the « SDK » tab reads; and the opening of the pull
/// request of the initialisation. A forge that cannot be reached is
/// <c>SdkRepositoryForgeUnavailableException</c>.
/// </summary>
internal interface ISdkRepositoryForge
{
    /// <summary>
    /// The manifest at <paramref name="manifest"/> on the default branch of the repository, or, when it holds none, the pull
    /// request open from <paramref name="branch"/>; none when Foundry's application cannot read the repository.
    /// </summary>
    Task<SdkRepositoryReading?> ReadAsync(RepositoryName repository, string manifest, BranchName branch, CancellationToken cancellationToken);

    /// <summary>
    /// The pull request open from <paramref name="branch"/>, the one of the regeneration, with the manifest of that branch; none
    /// when none is open, or Foundry's application cannot read the repository.
    /// </summary>
    Task<SdkRegenerationReading?> RegenerationAsync(RepositoryName repository, string manifest, BranchName branch, CancellationToken cancellationToken);

    /// <summary>
    /// Opens the pull request onto the default branch, which a repository without a commit gets first; writes nothing more
    /// once its branch is found already open in a pull request.
    /// </summary>
    Task OpenAsync(RepositoryName repository, SdkPullRequest pullRequest, CancellationToken cancellationToken);
}

/// <summary>What one read of an SDK repository finds: the text of its manifest, or the pull request open from the branch of its initialisation.</summary>
internal sealed record SdkRepositoryReading(string? Manifest, Uri? OpenPullRequest);

/// <summary>The pull request open from the branch of the regeneration, and the text of the manifest of that branch; none when it holds none.</summary>
internal sealed record SdkRegenerationReading(Uri PullRequest, string? Manifest);

/// <summary>
/// The pull request of an initialisation: its branch, its title, its body and its files; and, on a forge whose pipeline Foundry
/// runs itself before it opens the pull request, what the body adds of that run, whose address is only known then.
/// </summary>
internal sealed record SdkPullRequest(BranchName Branch, string Title, string Body, IReadOnlyList<SdkFile> Files, Func<Uri, string> OfRun);
