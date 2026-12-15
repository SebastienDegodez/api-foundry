using Foundry.Application.Design;
using Foundry.Application.Design.Published;
using Foundry.Application.TeamSpace;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// The team space's port <see cref="IBranchFiles"/> answered by Test design's published query
/// <see cref="IDesignRepositoryFiles"/> (§11 Isolation): the files of a branch, translated from its plain record
/// (<see cref="PublishedRepositoryFiles"/>) into the team space's own <see cref="BranchFiles"/>. The refusal of the forge is
/// translated into the team space's own exception.
/// </summary>
internal sealed class DesignBranchFiles(IDesignRepositoryFiles files) : IBranchFiles
{
    public async ValueTask<BranchFiles?> FilesOnAsync(RepositoryBranch branch, CancellationToken cancellationToken)
    {
        try
        {
            return await files.FilesOnAsync(branch, cancellationToken) is { } published ? new BranchFiles(published.Paths, published.Truncated) : null;
        }
        catch (RepositoryUnavailableException unavailable)
        {
            throw new RepositoryFilesUnavailableException(unavailable.Forge, unavailable);
        }
    }
}
