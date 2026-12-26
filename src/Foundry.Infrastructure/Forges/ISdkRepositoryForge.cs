using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Forges;

/// <summary>
/// What a forge answers and does, as Foundry's application, for the initialisation of an SDK repository (EP-007): in one read
/// of the repository, the text of the manifest its default branch holds with the regeneration a pull request proposes, else the
/// pull request open from the branch of the initialisation; and the opening of the pull request of the initialisation. A forge that cannot be reached is
/// <c>SdkRepositoryForgeUnavailableException</c>.
/// </summary>
internal interface ISdkRepositoryForge
{
    /// <summary>
    /// The manifest at <paramref name="manifest"/> on the default branch of the repository, with the pull request open from the
    /// branch of the regeneration and the manifest of that branch; or, when the default branch holds none, the pull request open
    /// from the branch of the initialisation; none when Foundry's application cannot read the repository.
    /// </summary>
    Task<SdkRepositoryReading?> ReadAsync(RepositoryName repository, string manifest, SdkBranches branches, CancellationToken cancellationToken);

    /// <summary>
    /// Opens the pull request onto the default branch, which a repository without a commit gets first; writes nothing more
    /// once its branch is found already open in a pull request.
    /// </summary>
    Task OpenAsync(RepositoryName repository, SdkPullRequest pullRequest, CancellationToken cancellationToken);
}

/// <summary>The branches Foundry and the CI of an SDK repository open their pull requests from: its initialisation, then its regenerations.</summary>
internal sealed record SdkBranches(BranchName Initialisation, BranchName Regeneration);

/// <summary>
/// What one read of an SDK repository finds: the text of its manifest and its regeneration proposed, if any; or the pull request
/// open from the branch of its initialisation.
/// </summary>
internal sealed record SdkRepositoryReading(string? Manifest, Uri? OpenPullRequest, SdkRegenerationReading? Regeneration = null);

/// <summary>The pull request open from the branch of the regeneration, and the text of the manifest of that branch; none when it holds none.</summary>
internal sealed record SdkRegenerationReading(Uri PullRequest, string? Manifest);

/// <summary>
/// The pull request of an initialisation: its branch, its title, its body and its files; and, on a forge whose pipeline Foundry
/// runs itself before it opens the pull request, what the body adds of that run, whose address is only known then.
/// </summary>
internal sealed record SdkPullRequest(BranchName Branch, string Title, string Body, IReadOnlyList<SdkFile> Files, Func<Uri, string> OfRun);
