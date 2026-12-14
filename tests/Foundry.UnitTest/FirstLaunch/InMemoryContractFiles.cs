using Foundry.Application.Shared.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.FirstLaunch;

/// <summary>The files of the branches of in-memory repositories, in forge order.</summary>
internal sealed class InMemoryContractFiles : IRepositoryContractFilesGateway
{
    public ValueTask<RepositoryFiles?> FilesOnAsync(RepositoryBranch branch, CancellationToken cancellationToken) =>
        ValueTask.FromResult<RepositoryFiles?>(FilesOn(branch));

    private readonly Dictionary<RepositoryBranch, IReadOnlyList<string>> files = [];

    public void Hold(RepositoryBranch branch, IReadOnlyList<string> paths) => files[branch] = [.. paths];

    public RepositoryFiles? FilesOn(RepositoryBranch branch) =>
        files.TryGetValue(branch, out var paths) ? new RepositoryFiles(paths, false) : null;
}
