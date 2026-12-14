using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.Design;

/// <summary>Port: the files of a branch of a repository; none when the forge knows no such branch.</summary>
public interface IRepositoryContractFilesGateway
{
    /// <summary>The files of the branch; none when the forge knows no such branch.</summary>
    ValueTask<RepositoryFiles?> FilesOnAsync(RepositoryBranch branch, CancellationToken cancellationToken);
}
