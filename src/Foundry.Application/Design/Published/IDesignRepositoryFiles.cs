using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design.Published;

/// <summary>
/// Published query interface of Test design: the files of a branch of a repository, as the forge lists them, as a plain
/// record. Implemented by <see cref="RepositoryFilesOfDesign"/>.
/// </summary>
public interface IDesignRepositoryFiles
{
    /// <summary>The files of the branch; none when the forge knows no such branch; refused with <see cref="RepositoryUnavailableException"/> when the forge does not answer.</summary>
    ValueTask<PublishedRepositoryFiles?> FilesOnAsync(RepositoryBranch branch, CancellationToken cancellationToken);
}
