using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.Design;

/// <summary>Port: the files of a branch of a repository; none when the forge knows no such branch.</summary>
public interface IRepositoryContractFilesGateway
{
    RepositoryFiles? FilesOn(RepositoryBranch branch);

    /// <summary>The async twin of <see cref="FilesOn"/>: the same files, read without blocking.</summary>
    ValueTask<RepositoryFiles?> FilesOnAsync(RepositoryBranch branch, CancellationToken cancellationToken);
}
