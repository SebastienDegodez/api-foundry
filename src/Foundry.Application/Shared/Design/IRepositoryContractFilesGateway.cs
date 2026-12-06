using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.Design;

/// <summary>Port: the files of a branch of a repository; none when the forge knows no such branch.</summary>
public interface IRepositoryContractFilesGateway
{
    RepositoryFiles? FilesOn(RepositoryBranch branch);
}
