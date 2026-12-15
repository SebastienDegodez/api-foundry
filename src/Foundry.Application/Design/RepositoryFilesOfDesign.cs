using Foundry.Application.Design.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// The implementation of <see cref="IDesignRepositoryFiles"/>: the files of a branch, read through
/// <see cref="IRepositoryContractFilesGateway"/>, as a plain record. No entry point: the adapters of the other contexts call
/// it through the interface, the composition root registers it.
/// </summary>
public sealed class RepositoryFilesOfDesign(IRepositoryContractFilesGateway files) : IDesignRepositoryFiles
{
    public async ValueTask<PublishedRepositoryFiles?> FilesOnAsync(RepositoryBranch branch, CancellationToken cancellationToken) =>
        await files.FilesOnAsync(branch, cancellationToken) is { } found ? new PublishedRepositoryFiles(found.Paths, found.Truncated) : null;
}
