using Foundry.Application.Catalogue;
using Foundry.Application.Design.Published;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Forges;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// Adapter of <see cref="IGuideFoldersGateway"/>: the file the importer of an API reads in a repository an administrator bound, told by
/// Test design's published <see cref="IDesignOwnedApis"/>, gives the folder of its guides, read on the forge of that repository
/// (<see cref="IRepositoryFilesForge"/>). A forge Foundry has no access to gives no folder.
/// </summary>
internal sealed class ForgeGuideFolders(IDesignOwnedApis owned, IReadOnlyDictionary<Forge, IRepositoryFilesForge> forges) : IGuideFoldersGateway
{
    /// <summary>The name of the folder, beside the contract of the API.</summary>
    internal const string Name = "guides";

    public async Task<IReadOnlyDictionary<ApiIdentity, RepositoryFolder>> FoldersAsync(CancellationToken cancellationToken)
    {
        try
        {
            return BesideContracts.Of(await owned.ServedAsync(cancellationToken).ConfigureAwait(false), forges.ContainsKey)
                .ToDictionary(contract => contract.Key, contract => Beside(contract.Value));
        }
        catch (MicrocksUnavailableException unavailable)
        {
            throw new CatalogueMicrocksUnavailableException(unavailable);
        }
    }

    public Task<IReadOnlyList<RepositoryFile>> FilesInAsync(RepositoryFolder folder, CancellationToken cancellationToken) =>
        forges[folder.Repository.Forge].FilesInAsync(folder, cancellationToken);

    public Task<RepositoryText?> TextOfAsync(RepositoryFolder folder, RepositoryFile file, CancellationToken cancellationToken) =>
        forges[folder.Repository.Forge].TextOfAsync(folder, file, cancellationToken);

    private static RepositoryFolder Beside(PublishedContractFile contract) =>
        new(contract.Repository, contract.Path[..(contract.Path.LastIndexOf('/') + 1)] + Name, contract.Revision);
}
