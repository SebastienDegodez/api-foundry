using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// Port: the files of a branch of a repository, as its forge lists them (E5.6). The team space reads no forge itself: the
/// composition root answers it through Test design's published query <c>IDesignRepositoryFiles</c>, whose answer the adapter
/// translates into <see cref="BranchFiles"/>.
/// </summary>
public interface IBranchFiles
{
    /// <summary>The files of the branch; none when the forge knows no such branch; refused with <see cref="RepositoryFilesUnavailableException"/> when the forge does not answer.</summary>
    ValueTask<BranchFiles?> FilesOnAsync(RepositoryBranch branch, CancellationToken cancellationToken);
}
