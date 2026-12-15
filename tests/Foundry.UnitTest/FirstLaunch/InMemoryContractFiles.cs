using Foundry.Application.TeamSpace;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.FirstLaunch;

/// <summary>The files of the branches of in-memory repositories, in forge order.</summary>
internal sealed class InMemoryContractFiles : IBranchFiles
{
    public ValueTask<BranchFiles?> FilesOnAsync(RepositoryBranch branch, CancellationToken cancellationToken) =>
        ValueTask.FromResult<BranchFiles?>(FilesOn(branch));

    private readonly Dictionary<RepositoryBranch, IReadOnlyList<string>> files = [];

    public void Hold(RepositoryBranch branch, IReadOnlyList<string> paths) => files[branch] = [.. paths];

    public BranchFiles? FilesOn(RepositoryBranch branch) =>
        files.TryGetValue(branch, out var paths) ? new BranchFiles(paths, false) : null;
}
